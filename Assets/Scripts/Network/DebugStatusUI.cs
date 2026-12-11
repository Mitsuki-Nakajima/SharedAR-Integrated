// ============================================================================
// Mariam code addition
// File: Scripts/Network/DebugStatusUI.cs
// Changes from your version:
//  [REMOVED] using Photon.Pun; PhotonNetwork.IsConnected / CurrentRoom.PlayerCount
//  [REMOVED] SharedAnchorManager.Instance.OnAlignmentComplete (that script is deleted)
//  [CHANGED] anchor line now reads AlignmentManager.IsAligned / IsLocked
//  [CHANGED] network line reads NetworkManager state; host shows its IP so the
//            client knows where to connect
//  [CHANGED] player count = number of spawned NetworkedPlayerPose objects
//            (works on host and client; ConnectedClients is server-only)
//  [KEPT]    follow-the-head behaviour and all serialized fields
//  [CHANGED] FindObjectOfType -> FindFirstObjectByType (Unity 6)
// ============================================================================
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class DebugStatusUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI networkStatusText;
    [SerializeField] private TextMeshProUGUI anchorStatusText;
    [SerializeField] private TextMeshProUGUI playerCountText;
    [SerializeField] private Transform       followTarget; // assign centerEyeAnchor

    [Header("References (auto-found if empty)")]
    [SerializeField] private AlignmentManager alignmentManager;   // [ADDED]

    [Header("UI Follow Settings")]
    [SerializeField] private Vector3 offsetFromHead = new Vector3(0f, -0.15f, 0.8f);
    [SerializeField] private float   followSpeed    = 4f;

    private int   playerCount;        // [ADDED]
    private float nextCountTime;      // [ADDED]

    private void Start()
    {
        if (alignmentManager == null)
            alignmentManager = FindFirstObjectByType<AlignmentManager>();

        if (followTarget == null && Camera.main != null)
        {
            followTarget = Camera.main.transform;
        }
    }

    private void Update()
    {
        UpdateText();
        FollowHead();
    }

    private void UpdateText()
    {
        NetworkManager nm = NetworkManager.Singleton;

        // [CHANGED] Heading + coloured state: OK = green, waiting = yellow, error = red.
        if (networkStatusText)
        {
            string status, color;
            if (nm == null) { status = "No NetworkManager"; color = StatusColors.Error; }
            else if (nm.IsServer && nm.IsListening)
            {
                status = $"Hosting  {SharedARNetworkManager.Instance?.LocalIp}";
                color = StatusColors.Ok;
            }
            else if (nm.IsConnectedClient) { status = "Connected (Client)"; color = StatusColors.Ok; }
            else if (nm.IsClient) { status = "Connecting..."; color = StatusColors.Wait; }
            else { status = "Offline  -  X to host"; color = StatusColors.Wait; }

            networkStatusText.text = StatusColors.Line("Network", status, color);
        }

        if (anchorStatusText)
        {
            string state = "Waiting for QR...", color = StatusColors.Wait;
            if (alignmentManager == null) { state = "No AlignmentManager"; color = StatusColors.Error; }
            else if (alignmentManager.IsAligned)
            {
                state = alignmentManager.IsLocked ? "Aligned (locked)" : "Aligned";
                color = StatusColors.Ok;
            }
            anchorStatusText.text = StatusColors.Line("Anchor", state, color);
        }

        if (playerCountText)
        {
            if (Time.time >= nextCountTime)
            {
                nextCountTime = Time.time + 0.5f;
                playerCount = CountPlayers();
            }
            string color = playerCount >= 2 ? StatusColors.Ok : StatusColors.Wait;
            playerCountText.text = StatusColors.Line("Players", $"{playerCount} / 2", color);
        }
    }

    // [CHANGED] Count only spawned player objects (one PlayerAvatar per connection).
    // The in-scene "GameObject" also has a NetworkedPlayerPose and is spawned by the
    // host, so counting every NetworkedPlayerPose gave one extra player.
    private static int CountPlayers()
    {
        int count = 0;
        foreach (var pose in FindObjectsByType<NetworkedPlayerPose>(FindObjectsInactive.Exclude))
        {
            if (pose.IsSpawned && pose.NetworkObject != null && pose.NetworkObject.IsPlayerObject)
                count++;
        }
        return count;
    }

    private bool placed;   // [ADDED] snap in front of the head on the first frame

    private void FollowHead()
    {
        if (followTarget == null) return;

        // [CHANGED] Offset is applied in the head's yaw-only frame (x right, y up, z forward),
        // so looking up/down does not swing the panel, and the distance stays constant.
        Vector3 forward = Vector3.ProjectOnPlane(followTarget.forward, Vector3.up);
        if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(followTarget.up, Vector3.up);
        Quaternion yaw = Quaternion.LookRotation(forward.normalized, Vector3.up);
        Vector3 targetPos = followTarget.position + yaw * offsetFromHead;

        if (!placed)
        {
            transform.position = targetPos;
            placed = true;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);
        }

        // Always face the player
        transform.LookAt(followTarget);
        transform.Rotate(0f, 180f, 0f);
    }
}
