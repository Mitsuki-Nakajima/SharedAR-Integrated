// ============================================================================
// Editor-only join panel: lets the Editor connect as a Client to a host (e.g.
// the Quest started with X), using the IP the Quest shows on its status panel.
// Type the IP in the Inspector (hostAddress) or in the Game view panel during
// Play, then press Join. Does nothing in player builds.
// ============================================================================
using Unity.Netcode;
using UnityEngine;

public class EditorJoinPanel : MonoBehaviour
{
    [Tooltip("Host IP shown on the Quest status panel, e.g. 192.168.0.23.")]
    public string hostAddress = "";

    [Tooltip("Show the join panel in the Game view during Play.")]
    public bool showPanel = true;

    public enum PanelPosition { TopRight, Center }

    [Tooltip("Where to draw the panel. Top-left is taken by the EditorXRSimulator help.")]
    public PanelPosition position = PanelPosition.TopRight;

    const float PanelWidth = 340f;
    const float PanelHeight = 150f;
    const float Margin = 10f;

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!showPanel)
            return;

        var nm = NetworkManager.Singleton;
        var net = SharedARNetworkManager.Instance;

        Rect area = position == PanelPosition.Center
            ? new Rect((Screen.width - PanelWidth) * 0.5f, (Screen.height - PanelHeight) * 0.5f, PanelWidth, PanelHeight)
            : new Rect(Screen.width - PanelWidth - Margin, Margin, PanelWidth, PanelHeight);
        GUILayout.BeginArea(area, GUI.skin.box);
        GUILayout.Label("Join Quest host (Editor)");

        GUILayout.BeginHorizontal();
        GUILayout.Label("Host IP", GUILayout.Width(55));
        hostAddress = GUILayout.TextField(hostAddress ?? "", GUILayout.Width(170));
        GUILayout.EndHorizontal();

        bool listening = nm != null && nm.IsListening;
        GUILayout.BeginHorizontal();
        GUI.enabled = !listening && net != null && !string.IsNullOrWhiteSpace(hostAddress);
        if (GUILayout.Button("Join", GUILayout.Width(110)))
            net.StartAsClient(hostAddress.Trim());
        GUI.enabled = listening && net != null;
        if (GUILayout.Button("Disconnect", GUILayout.Width(110)))
            net.Shutdown();
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        string status = net == null ? "No SharedARNetworkManager" : net.StatusMessage;
        if (nm != null && nm.IsConnectedClient && !nm.IsHost)
            status = $"Connected to {hostAddress}";
        else if (net != null && !net.CanConnect)
            status = "Not aligned yet (cannot connect)";
        GUILayout.Label(status);
        GUILayout.EndArea();
    }
#endif
}
