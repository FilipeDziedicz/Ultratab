using Ultratab.Core;

namespace Ultratab.Desktop.Native;

internal sealed class SavedWindow
{
    public SavedWindow(IntPtr handle, NativeMethods.WINDOWPLACEMENT placement, ScreenRect bounds)
    {
        Handle = handle;
        Placement = placement;
        Bounds = bounds;
    }

    public IntPtr Handle { get; }
    public NativeMethods.WINDOWPLACEMENT Placement { get; set; }
    public ScreenRect Bounds { get; set; }
    public bool HiddenByGroup { get; set; }
}
