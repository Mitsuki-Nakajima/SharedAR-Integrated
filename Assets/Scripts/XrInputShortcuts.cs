using UnityEngine;
using UnityEngine.InputSystem;

public class XrInputShortcuts : MonoBehaviour
{
    [Tooltip("The host headset's local IP, used by the client headset.")]
    [SerializeField] private string hostAddress = "127.0.0.1";

    private InputAction host, join, spawn, despawn;

    private void OnEnable()
    {
        host    = Make("<XRController>{LeftHand}/{PrimaryButton}",    OnHost);     // X
        join    = Make("<XRController>{LeftHand}/{SecondaryButton}",  OnJoin);     // Y
        spawn   = Make("<XRController>{RightHand}/{PrimaryButton}",   OnSpawn);    // A
        despawn = Make("<XRController>{RightHand}/{SecondaryButton}", OnDespawn);  // B
    }

    private InputAction Make(string path, System.Action<InputAction.CallbackContext> callback)
    {
        var action = new InputAction(binding: path);
        action.performed += callback;
        action.Enable();
        return action;
    }

    private void OnDisable()
    {
        foreach (var a in new[] { host, join, spawn, despawn })
        {
            a.Disable();
            a.Dispose();
        }
    }

    private void OnHost(InputAction.CallbackContext _)
    {
        if (SharedARNetworkManager.Instance != null) SharedARNetworkManager.Instance.StartAsHost();
    }

    private void OnJoin(InputAction.CallbackContext _)
    {
        if (SharedARNetworkManager.Instance != null) SharedARNetworkManager.Instance.StartAsClient(hostAddress);
    }

    private void OnSpawn(InputAction.CallbackContext _)
    {
        if (SharedObjectSpawner.Instance != null) SharedObjectSpawner.Instance.SpawnSharedObject();
    }

    private void OnDespawn(InputAction.CallbackContext _)
    {
        if (SharedObjectSpawner.Instance != null) SharedObjectSpawner.Instance.DespawnSharedObject();
    }
}
