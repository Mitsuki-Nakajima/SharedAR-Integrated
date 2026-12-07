using Unity.Netcode;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public class RigSwitcher : MonoBehaviour
{
    public enum RigMode { MetaOvr, UnityXr }

    [Header("Meta rig")]
    [SerializeField] GameObject metaRig;        // OVRCameraRig
    [SerializeField] Transform metaHead;        // CenterEyeAnchor
    [SerializeField] Transform metaLeftHand;    // LeftHandAnchor
    [SerializeField] Transform metaRightHand;   // RightHandAnchor

    [Header("Unity XR Origin")]
    [SerializeField] GameObject unityXrRig;     // XR Origin (VR)
    [SerializeField] Transform xrHead;          // Main Camera under XR Origin
    [SerializeField] Transform xrLeftHand;      // Left Controller
    [SerializeField] Transform xrRightHand;     // Right Controller

    [Header("Target")]
    [SerializeField] SharedPlayerPoseProvider poseProvider;
    [SerializeField] RigMode startMode = RigMode.MetaOvr;

    public RigMode Current { get; private set; }

    void Awake() => Apply(startMode);

#if UNITY_EDITOR
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.digit9Key.wasPressedThisFrame)
            Toggle();
    }
#endif

    public void Toggle() =>
        Apply(Current == RigMode.MetaOvr ? RigMode.UnityXr : RigMode.MetaOvr);

    public void Apply(RigMode mode)
    {
        var nm = NetworkManager.Singleton;
        if (nm != null && nm.IsListening)
        {
            Debug.LogWarning("[RigSwitch] Shut down the session before switching rigs.");
            return;
        }

        bool meta = mode == RigMode.MetaOvr;

        if (!meta && unityXrRig == null)
        {
            Debug.LogWarning("[RigSwitch] Unity XR rig is not assigned yet.");
            return;
        }

        Current = mode;
        if (metaRig != null) metaRig.SetActive(meta);
        if (unityXrRig != null) unityXrRig.SetActive(!meta);

        if (poseProvider != null)
        {
            poseProvider.head = meta ? metaHead : xrHead;
            poseProvider.leftHand = meta ? metaLeftHand : xrLeftHand;
            poseProvider.rightHand = meta ? metaRightHand : xrRightHand;
        }

        Debug.Log($"[RigSwitch] Active rig: {mode}");
    }
}
