// ============================================================================
// Editor-only test helper for Multiplayer Play Mode (MPPM).
// Main Editor starts as Host, every virtual player starts as Client on
// 127.0.0.1 once alignment allows it. Also logs [MppmCheck] lines with the
// head / hand poses each instance sends and receives, so host <-> client sync
// can be checked from the two consoles. Does nothing in player builds.
// ============================================================================
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class MppmAutoConnect : MonoBehaviour
{
    [Tooltip("Start Host / Client automatically when entering Play Mode.")]
    public bool autoConnect = true;

    [Tooltip("Log the sent and received shared poses every logInterval seconds.")]
    public bool logPoses = true;
    public float logInterval = 2f;

    [Tooltip("Seconds to wait before a virtual player connects, so the host is up first.")]
    public float clientDelay = 3f;

#if UNITY_EDITOR
    private IEnumerator Start()
    {
        if (logPoses)
            StartCoroutine(LogPoses());

        if (!autoConnect)
            yield break;

        bool isMain = Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor;
        if (!isMain)
            yield return new WaitForSeconds(clientDelay);

        SharedARNetworkManager net = null;
        while (net == null || !net.CanConnect)
        {
            net = SharedARNetworkManager.Instance;
            yield return null;
        }

        var nm = NetworkManager.Singleton;
        if (nm == null || nm.IsListening)
            yield break;

        Debug.Log($"[MppmCheck] {(isMain ? "Main Editor -> Host" : "Virtual player -> Client")}");
        if (isMain) net.StartAsHost();
        else net.StartAsClient("127.0.0.1");
    }

    private IEnumerator LogPoses()
    {
        var wait = new WaitForSeconds(logInterval);
        while (true)
        {
            yield return wait;

            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening)
                continue;

            string role = nm.IsHost ? "Host" : nm.IsClient ? "Client" : "Server";
            var poses = FindObjectsByType<NetworkedPlayerPose>(FindObjectsInactive.Exclude);
            foreach (var p in poses)
            {
                if (!p.IsSpawned)
                    continue;

                bool valid = p.TryGetSharedPlayerPose(out SharedPlayerPose pose);
                Debug.Log($"[MppmCheck] {role} local={nm.LocalClientId} clients={nm.ConnectedClientsIds.Count} " +
                          $"obj={p.NetworkObjectId} owner={p.OwnerClientId}{(p.IsOwner ? "(me)" : "")} valid={valid} " +
                          $"head={pose.head.position.ToString("F3")} L={pose.leftHand.position.ToString("F3")} " +
                          $"R={pose.rightHand.position.ToString("F3")}");
            }
        }
    }
#endif
}
