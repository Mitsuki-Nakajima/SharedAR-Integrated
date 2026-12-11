// ============================================================================
// Shared status colours (rich-text hex) for the Quest/Editor status panel and
// the Editor join panel: OK = green, waiting = yellow, error = red.
// ============================================================================
public static class StatusColors
{
    public const string Ok = "#4CE07A";
    public const string Wait = "#FFD54A";
    public const string Error = "#FF5C5C";
    public const string Heading = "#FFFFFF";

    public static string Line(string heading, string state, string color) =>
        $"<color={Heading}><b>{heading}</b></color>  <color={color}>{state}</color>";
}
