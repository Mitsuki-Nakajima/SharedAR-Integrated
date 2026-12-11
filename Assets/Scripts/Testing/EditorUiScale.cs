// ============================================================================
// Scale factor for the Editor's IMGUI overlays (EditorJoinPanel, EditorXRSimulator
// help): Screen.dpi / 96, so text stays readable on Retina displays
// (e.g. 257 dpi -> ~2.7x), times an optional user multiplier. Capped so the help box
// (top-left) and the join panel (top-right) still fit side by side.
// ============================================================================
using UnityEngine;

public static class EditorUiScale
{
    const float ReferenceDpi = 96f;
    // Help box (320) + join panel (360) + margins, in 96-dpi units.
    const float OverlaysBaseWidth = 720f;

    public static float Get(float userScale = 1f)
    {
        float dpiScale = Screen.dpi > 0f ? Screen.dpi / ReferenceDpi : 1f;
        float fit = Screen.width / OverlaysBaseWidth;
        return Mathf.Clamp(dpiScale * Mathf.Max(0.1f, userScale), 1f, Mathf.Max(1f, Mathf.Min(4f, fit)));
    }

    public static int Font(float baseSize, float scale) => Mathf.RoundToInt(baseSize * scale);

    public static RectOffset Offset(int l, int r, int t, int b, float scale) =>
        new RectOffset(Mathf.RoundToInt(l * scale), Mathf.RoundToInt(r * scale),
                       Mathf.RoundToInt(t * scale), Mathf.RoundToInt(b * scale));
}
