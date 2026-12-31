namespace Ultratab.Core;

/// <summary>
/// Facts about one top-level window, collected by the Windows layer.
/// The eligibility rules live here so they can be tested without Win32.
/// </summary>
public sealed class WindowSnapshot
{
    public long Handle { get; init; }
    public string Title { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public string ClassName { get; init; } = "";
    public bool Visible { get; init; }
    public bool Minimized { get; init; }
    public bool Cloaked { get; init; }
    public bool ToolWindow { get; init; }
    public bool NoActivate { get; init; }
    public bool HasOwner { get; init; }
    public bool IsSelf { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
}
