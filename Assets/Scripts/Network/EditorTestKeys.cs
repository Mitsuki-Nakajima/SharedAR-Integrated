using UnityEngine;
using UnityEngine.InputSystem;

public class EditorTestKeys : MonoBehaviour
{
#if UNITY_EDITOR
    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        var net = SharedARNetworkManager.Instance;
        if (net != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) net.StartAsHost();
            if (kb.digit2Key.wasPressedThisFrame) net.StartAsClient("127.0.0.1");
        }

        var spawner = SharedObjectSpawner.Instance;
        if (kb.digit3Key.wasPressedThisFrame)
        {
            if (spawner == null) Debug.LogError("[EditorTestKeys] No SharedObjectSpawner instance.");
            else spawner.SpawnSharedObject();
        }
        if (kb.digit4Key.wasPressedThisFrame && spawner != null)
            spawner.DespawnSharedObject();

        var obj = FindFirstObjectByType<NetworkedSharedObject>();
        if (kb.digit5Key.wasPressedThisFrame && obj != null) obj.Grab();
        if (kb.digit6Key.wasPressedThisFrame && obj != null) obj.Release();
    }
#endif
}
