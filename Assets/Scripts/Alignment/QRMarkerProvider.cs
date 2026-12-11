using System;
using System.Collections.Generic;
using System.Text;
using Meta.XR.MRUtilityKit;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// ============================================================================
// Ported from Marker-Based-Alignments (Assets/Scripts/Quest/QRMarkerProvider.cs,
// commit d630630 "multi-QR alignment from a fixed layout").
// [CHANGED for SharedAR] Now a MarkerProviderBase: AlignmentManager reads the pose
// through TryGetMarkerPose instead of the old FakeMarkerProvider/markerTarget hand-off.
// The QuestMarkerCalibrator (A-button) dependency is removed; in the Editor an optional
// editorFallback provider (e.g. FakeMarkerProvider) is used until a QR is seen.
// ============================================================================

/// <summary>
/// Drives AlignmentManager from MRUK QR code tracking.
/// Once a QR has been acquired, the last pose is kept while the QR is out of view,
/// so SharedSpace stays aligned.
///
/// QR coordinate frame (MRUKTrackable transform, MRUK v209):
///   - origin = centre of the QR code
///   - local X / Y span the code's surface; +Y is the code's "up" (top edge direction)
///   - local +Z is the surface NORMAL, pointing OUT of the printed face toward the viewer.
///     (MRUK treats the code as a plane anchor; MRUKAnchor.Raycast only accepts rays
///     travelling toward local -Z, i.e. the visible face is the +Z side.)
///
/// SharedSpace content assumes Y-up, so each QR is converted to a gravity-aligned
/// "heading" frame (see <see cref="QRHeading"/>): up = world up, forward =
///   - QR lying flat on a table (+Z ≈ up): the code's +Y (its top edge)
///   - QR on a wall (+Z horizontal):       the code's +Z (out of the wall)
///
/// Two modes:
///   - Single QR (layout empty): the first accepted QR (optionally matching
///     <see cref="payloadFilter"/>) becomes the shared origin.
///   - Fixed layout (layout not empty): every QR listed in <see cref="layout"/> has a known
///     pose in shared space. All visible layout QRs are fitted together (2D rigid fit:
///     yaw + translation, height averaged), so rotation error shrinks with QR spacing and
///     alignment survives any single QR being occluded. All devices must use the same layout.
/// </summary>
public class QRMarkerProvider : MarkerProviderBase
{
    public enum DetectionState
    {
        WaitingForPermission,
        Searching,
        Tracking,
        Lost
    }

    [Serializable]
    public class LayoutEntry
    {
        [Tooltip("QR text payload, e.g. ORIGIN, QR-1.")]
        public string payload = "ORIGIN";

        [Tooltip("QR centre in shared space, centimetres. x = right, y = up, z = forward (shared +Z).")]
        public Vector3 positionCm;

        [Tooltip("QR heading in shared space, degrees around up (0 = QR heading points along shared +Z). " +
                 "Heading = the QR's top edge for a flat QR, or out of the wall for a wall QR.")]
        public float headingDeg;
    }

    [Header("Editor testing")]
    [Tooltip("Editor only: pose source used until a QR is seen (e.g. FakeMarkerProvider). Ignored in player builds.")]
    public MarkerProviderBase editorFallback;

    [Header("Single-QR mode")]
    [Tooltip("Only used when the layout is empty. Only accept codes whose text payload equals this. Empty = any QR.")]
    public string payloadFilter = "";

    [Header("Fixed layout (multi-QR)")]
    [Tooltip("Known QR poses in shared space. Leave empty for single-QR mode.")]
    public List<LayoutEntry> layout = new List<LayoutEntry>();
    [Tooltip("With 2+ QRs, below this spread (m) yaw is taken from the QR headings instead of their positions.")]
    public float minSpreadForPositionYaw = 0.15f;

    [Header("Behaviour")]
    [Tooltip("Keep following while tracked (otherwise align once per acquisition).")]
    public bool followWhileTracked = true;
    [Tooltip("Request com.oculus.permission.USE_SCENE at startup if not yet granted. MRUK will not start trackers without it.")]
    public bool requestScenePermission = true;

    [Header("Diagnostics")]
    [Tooltip("Log [QR] lines: subscription, trackables added/removed, and candidate tracking state every second.")]
    public bool verboseLogging = true;
    float logTimer;

    /// <summary>Raised when QR tracking is acquired or re-acquired and alignment snaps to it. Args: marker pose, payload(s).</summary>
    public event Action<Pose, string> QRAligned;

    public DetectionState State { get; private set; } = DetectionState.Searching;
    public string LastPayload { get; private set; }
    public int AcquisitionCount { get; private set; }
    public int VisibleCount { get; private set; }
    /// <summary>RMS distance (cm) between observed QR centres and the fitted layout. 0 with fewer than 2 QRs.</summary>
    public float FitErrorCm { get; private set; }

    readonly List<MRUKTrackable> candidates = new List<MRUKTrackable>();
    readonly Dictionary<string, LayoutEntry> layoutByPayload = new Dictionary<string, LayoutEntry>();
    bool wasVisible;
    bool subscribed;
    Pose lastPose;
    bool hasLastPose;   // field; Update() has its own local 'hasPose'

    bool UseLayout => layout != null && layout.Count > 0;

    void Start()
    {
        RebuildLayoutIndex();
        RequestPermissionIfNeeded();
        TrySubscribe();
    }

    void OnValidate()
    {
        RebuildLayoutIndex();
    }

    void OnDestroy()
    {
        if (subscribed && MRUK.Instance != null)
        {
            MRUK.Instance.SceneSettings.TrackableAdded.RemoveListener(OnTrackableAdded);
            MRUK.Instance.SceneSettings.TrackableRemoved.RemoveListener(OnTrackableRemoved);
        }
    }

    void RebuildLayoutIndex()
    {
        layoutByPayload.Clear();
        if (layout == null)
            return;

        foreach (var entry in layout)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.payload))
                layoutByPayload[entry.payload] = entry;
        }
    }

    void RequestPermissionIfNeeded()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
        {
            State = DetectionState.WaitingForPermission;
            if (requestScenePermission)
                Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
        }
#endif
    }

    void TrySubscribe()
    {
        if (subscribed || MRUK.Instance == null)
            return;

        var settings = MRUK.Instance.SceneSettings;

        // Make sure QR tracking is requested even if the scene asset was not configured.
        var config = settings.TrackerConfiguration;
        if (!config.QRCodeTrackingEnabled)
        {
            config.QRCodeTrackingEnabled = true;
            settings.TrackerConfiguration = config;
        }

        settings.TrackableAdded.AddListener(OnTrackableAdded);
        settings.TrackableRemoved.AddListener(OnTrackableRemoved);
        subscribed = true;
        if (verboseLogging)
            Debug.Log($"[QR] Subscribed to MRUK trackables. QR tracking requested={settings.TrackerConfiguration.QRCodeTrackingEnabled}, " +
                      $"mode={(UseLayout ? $"layout({layout.Count})" : $"single(filter='{payloadFilter}')")}");
    }

    bool Accepts(MRUKTrackable trackable)
    {
        if (trackable == null || trackable.TrackableType != OVRAnchor.TrackableType.QRCode)
            return false;

        string payload = trackable.MarkerPayloadString;
        if (UseLayout)
            return payload != null && layoutByPayload.ContainsKey(payload);

        return string.IsNullOrEmpty(payloadFilter) || payload == payloadFilter;
    }

    void OnTrackableAdded(MRUKTrackable trackable)
    {
        bool accepted = Accepts(trackable);
        if (verboseLogging)
            Debug.Log($"[QR] Trackable added: type={trackable.TrackableType} payload='{trackable.MarkerPayloadString}' " +
                      $"tracked={trackable.IsTracked} accepted={accepted} pos={trackable.transform.position}");
        if (accepted && !candidates.Contains(trackable))
            candidates.Add(trackable);
    }

    void OnTrackableRemoved(MRUKTrackable trackable)
    {
        if (verboseLogging && trackable != null)
            Debug.Log($"[QR] Trackable removed: payload='{trackable.MarkerPayloadString}'");
        candidates.Remove(trackable);
    }

    void LogCandidates()
    {
        if (Time.realtimeSinceStartup < logTimer)
            return;
        logTimer = Time.realtimeSinceStartup + 1f;

        var sb = new StringBuilder($"[QR] state={State} candidates={candidates.Count}");
        foreach (var t in candidates)
            sb.Append($" | '{t.MarkerPayloadString}' tracked={t.IsTracked} pos={t.transform.position}");
        Debug.Log(sb.ToString());
    }

    void Update()
    {
        if (!subscribed)
            TrySubscribe();

        if (verboseLogging)
            LogCandidates();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (State == DetectionState.WaitingForPermission)
        {
            if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                return;
            State = DetectionState.Searching;
        }
#endif

        candidates.RemoveAll(t => t == null);

        bool hasPose = UseLayout
            ? TryFitLayout(out Pose pose, out string payloads)
            : TrySingle(out pose, out payloads);

        bool acquired = hasPose && !wasVisible;
        wasVisible = hasPose;

        if (!hasPose)
        {
            VisibleCount = 0;
            if (State == DetectionState.Tracking)
                State = DetectionState.Lost;
            return;
        }

        if (!acquired && !followWhileTracked)
            return;

        lastPose = pose;
        hasLastPose = true;

        State = DetectionState.Tracking;
        LastPayload = payloads;

        if (acquired)
        {
            if (verboseLogging)
                Debug.Log($"[QR] Acquired: {payloads} -> origin {pose.position}, yaw {pose.rotation.eulerAngles.y:F1}");
            AcquisitionCount++;
            QRAligned?.Invoke(pose, LastPayload);
        }
    }

    /// <summary>
    /// SharedSpace origin from the QR(s). Keeps the last pose while no QR is visible.
    /// In the Editor, falls back to <see cref="editorFallback"/> until a QR has been seen.
    /// </summary>
    public override bool TryGetMarkerPose(out Vector3 position, out Quaternion rotation)
    {
        if (hasLastPose)
        {
            position = lastPose.position;
            rotation = lastPose.rotation;
            return true;
        }

#if UNITY_EDITOR
        if (editorFallback != null && editorFallback != this)
            return editorFallback.TryGetMarkerPose(out position, out rotation);
#endif

        position = Vector3.zero;
        rotation = Quaternion.identity;
        return false;
    }

    bool TrySingle(out Pose pose, out string payload)
    {
        foreach (var t in candidates)
        {
            if (!t.IsTracked)
                continue;

            pose = QRHeading(t.transform);
            payload = t.MarkerPayloadString;
            VisibleCount = 1;
            FitErrorCm = 0f;
            return true;
        }

        pose = default;
        payload = null;
        return false;
    }

    /// <summary>
    /// Fits the shared-space origin to all visible layout QRs.
    /// Yaw convention: yaw(v) = atan2(v.x, v.z), i.e. Quaternion.Euler(0, yaw, 0) * Vector3.forward.
    /// </summary>
    bool TryFitLayout(out Pose pose, out string payloads)
    {
        var observed = new List<Vector3>();   // QR centres, world
        var expected = new List<Vector3>();   // QR centres, shared space (m)
        var headingYaw = new List<float>();   // per-QR estimate of the origin yaw
        var names = new StringBuilder();

        foreach (var t in candidates)
        {
            if (!t.IsTracked || !layoutByPayload.TryGetValue(t.MarkerPayloadString, out var entry))
                continue;

            Pose qr = QRHeading(t.transform);
            observed.Add(qr.position);
            expected.Add(entry.positionCm * 0.01f);
            headingYaw.Add(qr.rotation.eulerAngles.y - entry.headingDeg);

            if (names.Length > 0) names.Append(", ");
            names.Append(t.MarkerPayloadString);
        }

        VisibleCount = observed.Count;
        payloads = names.ToString();

        if (observed.Count == 0)
        {
            pose = default;
            FitErrorCm = 0f;
            return false;
        }

        // Centroids on the floor plane.
        Vector3 obsMean = Vector3.zero, expMean = Vector3.zero;
        for (int i = 0; i < observed.Count; i++)
        {
            obsMean += observed[i];
            expMean += expected[i];
        }
        obsMean /= observed.Count;
        expMean /= observed.Count;

        // Yaw: from positions when the QRs are spread out, otherwise from QR headings.
        float spread = 0f;
        float sinSum = 0f, cosSum = 0f;
        for (int i = 0; i < observed.Count; i++)
        {
            Vector3 a = expected[i] - expMean;
            Vector3 b = observed[i] - obsMean;
            spread = Mathf.Max(spread, new Vector2(a.x, a.z).magnitude);
            sinSum += a.z * b.x - a.x * b.z;
            cosSum += a.x * b.x + a.z * b.z;
        }

        float yaw;
        if (observed.Count >= 2 && spread >= minSpreadForPositionYaw)
        {
            yaw = Mathf.Atan2(sinSum, cosSum) * Mathf.Rad2Deg;
        }
        else
        {
            float s = 0f, c = 0f;
            foreach (float h in headingYaw)
            {
                s += Mathf.Sin(h * Mathf.Deg2Rad);
                c += Mathf.Cos(h * Mathf.Deg2Rad);
            }
            yaw = Mathf.Atan2(s, c) * Mathf.Rad2Deg;
        }

        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 origin = obsMean - rotation * expMean;

        // Residual as a quality indicator (how well the printed layout matches what is seen).
        float sq = 0f;
        for (int i = 0; i < observed.Count; i++)
            sq += (origin + rotation * expected[i] - observed[i]).sqrMagnitude;
        FitErrorCm = observed.Count >= 2 ? Mathf.Sqrt(sq / observed.Count) * 100f : 0f;

        pose = new Pose(origin, rotation);
        return true;
    }

    /// <summary>Gravity-aligned heading frame of a QR (see class comment).</summary>
    static Pose QRHeading(Transform qr)
    {
        Vector3 normal = qr.forward; // +Z: out of the printed face
        Vector3 heading = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.7f
            ? qr.up       // lying flat: use the code's top edge
            : normal;     // on a wall: face out of the wall

        heading = Vector3.ProjectOnPlane(heading, Vector3.up);
        Quaternion rotation = heading.sqrMagnitude > 1e-4f
            ? Quaternion.LookRotation(heading.normalized, Vector3.up)
            : Quaternion.identity;

        return new Pose(qr.position, rotation);
    }

    public string StatusText()
    {
        switch (State)
        {
            case DetectionState.WaitingForPermission:
                return "QR: waiting for Spatial Data permission";
            case DetectionState.Searching:
                return UseLayout ? $"QR: searching... (layout: {layout.Count})" : "QR: searching...";
            case DetectionState.Tracking:
                if (!UseLayout)
                    return $"QR: tracking  \"{LastPayload}\"";
                return VisibleCount >= 2
                    ? $"QR: {VisibleCount}/{layout.Count}  {LastPayload}  (fit {FitErrorCm:0.0} cm)"
                    : $"QR: {VisibleCount}/{layout.Count}  {LastPayload}";
            case DetectionState.Lost:
                return $"QR: lost  \"{LastPayload}\"  (holding last pose)";
            default:
                return "";
        }
    }
}
