using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(NetworkedSharedObject))]
[RequireComponent(typeof(XRGrabInteractable))]
public class SharedObjectXrGrabBridge : MonoBehaviour
{
    private NetworkedSharedObject shared;
    private XRGrabInteractable grab;

    private void Awake()
    {
        shared = GetComponent<NetworkedSharedObject>();
        grab = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        grab.firstSelectEntered.AddListener(OnGrab);
        grab.lastSelectExited.AddListener(OnRelease);
    }

    private void OnDisable()
    {
        grab.firstSelectEntered.RemoveListener(OnGrab);
        grab.lastSelectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        Debug.Log("[XrGrab] Grab");
        shared.Grab();
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        Debug.Log("[XrGrab] Release");
        shared.Release();
    }
}
