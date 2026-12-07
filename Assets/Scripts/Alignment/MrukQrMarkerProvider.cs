using System.Collections;
using Meta.XR.MRUtilityKit;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class MrukQrMarkerProvider : MarkerProviderBase
{
    [Tooltip("Leave empty to accept the first QR code seen. Otherwise the QR text must contain this.")]
    [SerializeField] private string requiredPayload = "shared-ar-anchor";

    [Tooltip("Convert the QR frame to an upright, yaw-only frame so SharedSpace is never tilted.")]
    [SerializeField] private bool levelToGravity = true;

    [Tooltip("Ask for the Spatial Data permission at startup if it isn't granted yet.")]
    [SerializeField] private bool requestScenePermission = true;

    private MRUKTrackable current;
    private bool subscribed;

    private IEnumerator Start()
    {
        RequestPermissionIfNeeded();

        while (MRUK.Instance == null) yield return null;

        var settings = MRUK.Instance.SceneSettings;

        // Make sure QR tracking is on even if the scene asset isn't configured.
        var config = settings.TrackerConfiguration;
        if (!config.QRCodeTrackingEnabled)
        {
            config.QRCodeTrackingEnabled = true;
            settings.TrackerConfiguration = config;
        }

        settings.TrackableAdded.AddListener(OnTrackableAdded);
        settings.TrackableRemoved.AddListener(OnTrackableRemoved);
        subscribed = true;
    }

    private void RequestPermissionIfNeeded()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (requestScenePermission &&
            !Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
        {
            Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
        }
#endif
    }

    private void OnTrackableAdded(MRUKTrackable trackable)
    {
        if (trackable.TrackableType != OVRAnchor.TrackableType.QRCode) return;

        string payload = trackable.MarkerPayloadString ?? "";
        if (!string.IsNullOrEmpty(requiredPayload) && !payload.Contains(requiredPayload)) return;

        current = trackable;
        Debug.Log($"[QR] Marker found: '{payload}'");
    }

    private void OnTrackableRemoved(MRUKTrackable trackable)
    {
        if (trackable == current)
        {
            current = null;
            Debug.Log("[QR] Marker lost");
        }
    }

    public override bool TryGetMarkerPose(out Vector3 position, out Quaternion rotation)
    {
        if (current != null && current.IsTracked)
        {
            Pose pose = ToMarkerPose(current.transform);
            position = pose.position;
            rotation = pose.rotation;
            return true;
        }

        position = Vector3.zero;
        rotation = Quaternion.identity;
        return false;
    }

    // QR frame: +Z points out of the printed face, +Y is the top edge.
    // Output: up = world up, forward = the code's heading projected onto the floor.
    private Pose ToMarkerPose(Transform qr)
    {
        if (!levelToGravity) return new Pose(qr.position, qr.rotation);

        Vector3 normal = qr.forward;
        Vector3 heading = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.7f
            ? qr.up       // flat on a table: use the top edge
            : normal;     // on a wall: face out of the wall
        heading = Vector3.ProjectOnPlane(heading, Vector3.up);

        Quaternion rotation = heading.sqrMagnitude > 1e-4f
            ? Quaternion.LookRotation(heading.normalized, Vector3.up)
            : Quaternion.identity;
        return new Pose(qr.position, rotation);
    }

    private void OnDestroy()
    {
        if (subscribed && MRUK.Instance != null)
        {
            var settings = MRUK.Instance.SceneSettings;
            settings.TrackableAdded.RemoveListener(OnTrackableAdded);
            settings.TrackableRemoved.RemoveListener(OnTrackableRemoved);
        }
    }
}
