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

    [Tooltip("Extra size multiplier on top of the automatic DPI scaling (Screen.dpi / 96).")]
    [Range(0.5f, 2f)] public float uiScale = 1f;

    // Sizes at 96 dpi; multiplied by EditorUiScale.Get(uiScale).
    const float PanelWidth = 360f;
    const float PanelHeight = 220f;   // upper bound; the box fits its content
    const float Margin = 10f;

#if UNITY_EDITOR
    private void OnGUI()
    {
        if (!showPanel)
            return;

        var nm = NetworkManager.Singleton;
        var net = SharedARNetworkManager.Instance;

        float k = EditorUiScale.Get(uiScale);
        var label = new GUIStyle(GUI.skin.label) { fontSize = EditorUiScale.Font(13, k), richText = true };
        var title = new GUIStyle(label) { fontStyle = FontStyle.Bold };
        var field = new GUIStyle(GUI.skin.textField) { fontSize = EditorUiScale.Font(14, k), padding = EditorUiScale.Offset(4, 4, 3, 3, k) };
        var button = new GUIStyle(GUI.skin.button) { fontSize = EditorUiScale.Font(13, k), padding = EditorUiScale.Offset(6, 6, 3, 3, k) };
        var box = new GUIStyle(GUI.skin.box) { padding = EditorUiScale.Offset(10, 10, 8, 8, k) };

        float w = PanelWidth * k, h = PanelHeight * k, m = Margin * k;
        Rect area = position == PanelPosition.Center
            ? new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h)
            : new Rect(Screen.width - w - m, m, w, h);

        // Area is only an upper bound; the box below sizes itself to its content.
        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(box);
        GUILayout.Label("Join Quest host (Editor)", title);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Host IP", label, GUILayout.Width(80 * k));
        hostAddress = GUILayout.TextField(hostAddress ?? "", field, GUILayout.Width(240 * k), GUILayout.Height(24 * k));
        GUILayout.EndHorizontal();

        bool listening = nm != null && nm.IsListening;
        GUILayout.BeginHorizontal();
        GUI.enabled = !listening && net != null && !string.IsNullOrWhiteSpace(hostAddress);
        if (GUILayout.Button("Join", button, GUILayout.Width(158 * k), GUILayout.Height(26 * k)))
            net.StartAsClient(hostAddress.Trim());
        GUI.enabled = listening && net != null;
        if (GUILayout.Button("Disconnect", button, GUILayout.Width(158 * k), GUILayout.Height(26 * k)))
            net.Shutdown();
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        // Same colours as the status panel: OK = green, waiting = yellow, error = red.
        string status;
        string color;
        if (net == null) { status = "No SharedARNetworkManager"; color = StatusColors.Error; }
        else if (nm != null && nm.IsConnectedClient && !nm.IsHost) { status = $"Connected to {hostAddress}"; color = StatusColors.Ok; }
        else if (!net.CanConnect) { status = "Not aligned yet (cannot connect)"; color = StatusColors.Wait; }
        else { status = net.StatusMessage; color = StatusColors.Wait; }
        GUILayout.Label($"<color={color}>{status}</color>", label);
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
#endif
}
