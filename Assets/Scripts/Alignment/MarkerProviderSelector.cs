using UnityEngine;
using UnityEngine.InputSystem;

public class ManualMarkerProvider : MarkerProviderBase
{
    [Tooltip("What to measure with, e.g. the right controller.")]
    [SerializeField] private Transform pointer;

    private InputAction calibrate;
    private Vector3 markerPosition;
    private Quaternion markerRotation = Quaternion.identity;
    private bool hasPose;

    private void OnEnable()
    {
        calibrate = new InputAction("CalibrateMarker");
        calibrate.AddBinding("<XRController>{RightHand}/{PrimaryButton}");
        calibrate.AddBinding("<Keyboard>/c");   // Editor testing
        calibrate.performed += OnCalibrate;
        calibrate.Enable();
    }

    private void OnDisable()
    {
        calibrate.performed -= OnCalibrate;
        calibrate.Disable();
        calibrate.Dispose();
    }

    private void OnCalibrate(InputAction.CallbackContext _)
    {
        if (pointer == null) return;

        // Upright, yaw-only frame, same idea as the QR levelling.
        Vector3 heading = Vector3.ProjectOnPlane(pointer.forward, Vector3.up);
        if (heading.sqrMagnitude < 1e-4f)
            heading = Vector3.ProjectOnPlane(pointer.up, Vector3.up);

        markerPosition = pointer.position;
        markerRotation = Quaternion.LookRotation(heading.normalized, Vector3.up);
        hasPose = true;
        Debug.Log($"[ManualMarker] Marker set at {markerPosition}");
    }

    public override bool TryGetMarkerPose(out Vector3 position, out Quaternion rotation)
    {
        position = markerPosition;
        rotation = markerRotation;
        return hasPose;
    }
}
