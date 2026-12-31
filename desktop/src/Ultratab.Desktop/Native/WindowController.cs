using Ultratab.Core;

namespace Ultratab.Desktop.Native;

/// <summary>
/// Moves, shows, hides, and focuses real top-level windows.
/// Windows stay owned by their own apps. This class does not call SetParent.
/// </summary>
internal sealed class WindowController
{
    private readonly Dictionary<long, SavedWindow> _saved = new();

    public bool IsAlive(long handle) => NativeMethods.IsWindow(ToHandle(handle));

    public bool IsMinimized(long handle) => NativeMethods.IsIconic(ToHandle(handle));

    public bool IsMaximized(long handle) => NativeMethods.IsZoomed(ToHandle(handle));

    public bool IsVisible(long handle) => NativeMethods.IsWindowVisible(ToHandle(handle));

    public string ReadTitle(long handle) => WindowCatalog.ReadTitle(ToHandle(handle));

    public ScreenRect? GetBounds(long handle)
    {
        if (!NativeMethods.GetWindowRect(ToHandle(handle), out var rect))
        {
            return null;
        }

        return new ScreenRect(rect.Left, rect.Top, rect.Width, rect.Height);
    }

    public void Remember(long handle)
    {
        var hwnd = ToHandle(handle);
        if (!NativeMethods.IsWindow(hwnd) || _saved.ContainsKey(handle))
        {
            return;
        }

        var placement = new NativeMethods.WINDOWPLACEMENT
        {
            length = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.WINDOWPLACEMENT>(),
        };
        NativeMethods.GetWindowPlacement(hwnd, ref placement);
        var bounds = GetBounds(handle) ?? new ScreenRect(0, 0, 800, 600);
        _saved[handle] = new SavedWindow(hwnd, placement, bounds);
    }

    public void ShowAndActivate(long handle)
    {
        var hwnd = ToHandle(handle);
        if (!NativeMethods.IsWindow(hwnd))
        {
            return;
        }

        if (NativeMethods.IsIconic(hwnd))
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
        }
        else
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
        }

        if (_saved.TryGetValue(handle, out var saved))
        {
            saved.HiddenByGroup = false;
        }

        ForceForeground(hwnd);
    }

    public void Hide(long handle)
    {
        var hwnd = ToHandle(handle);
        if (!NativeMethods.IsWindow(hwnd))
        {
            return;
        }

        var bounds = GetBounds(handle);
        if (bounds is not null && _saved.TryGetValue(handle, out var saved))
        {
            saved.Bounds = bounds.Value;
        }

        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_HIDE);
        if (_saved.TryGetValue(handle, out saved))
        {
            saved.HiddenByGroup = true;
        }
    }

    public void Minimize(long handle)
    {
        var hwnd = ToHandle(handle);
        if (!NativeMethods.IsWindow(hwnd))
        {
            return;
        }

        if (!NativeMethods.IsWindowVisible(hwnd))
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOWNOACTIVATE);
        }

        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_MINIMIZE);
        if (_saved.TryGetValue(handle, out var saved))
        {
            saved.HiddenByGroup = false;
        }
    }

    public bool TryMove(long handle, ScreenRect bounds)
    {
        var hwnd = ToHandle(handle);
        if (!NativeMethods.IsWindow(hwnd) || bounds.IsEmpty)
        {
            return false;
        }

        if (NativeMethods.IsZoomed(hwnd))
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
        }

        return NativeMethods.SetWindowPos(
            hwnd,
            IntPtr.Zero,
            bounds.X,
            bounds.Y,
            bounds.Width,
            bounds.Height,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    public void RaiseWithoutActivating(IntPtr tabBar)
    {
        NativeMethods.SetWindowPos(
            tabBar,
            NativeMethods.HWND_TOP,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void Release(long handle, bool restoreOriginalPlace)
    {
        var hwnd = ToHandle(handle);
        if (NativeMethods.IsWindow(hwnd))
        {
            if (restoreOriginalPlace && _saved.TryGetValue(handle, out var saved))
            {
                var placement = saved.Placement;
                placement.length = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.WINDOWPLACEMENT>();
                NativeMethods.SetWindowPlacement(hwnd, ref placement);
            }

            NativeMethods.ShowWindow(
                hwnd,
                NativeMethods.IsIconic(hwnd) ? NativeMethods.SW_RESTORE : NativeMethods.SW_SHOW);
        }

        _saved.Remove(handle);
    }

    public void ReleaseAll(bool restoreOriginalPlace)
    {
        foreach (var handle in _saved.Keys.ToList())
        {
            Release(handle, restoreOriginalPlace);
        }
    }

    public IReadOnlyCollection<long> SavedHandles => _saved.Keys.ToList();

    private static void ForceForeground(IntPtr hwnd)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        var currentThread = NativeMethods.GetCurrentThreadId();
        var foregroundThread = foreground == IntPtr.Zero
            ? 0
            : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        var targetThread = NativeMethods.GetWindowThreadProcessId(hwnd, out _);

        var attachedForeground = false;
        var attachedTarget = false;

        try
        {
            if (foregroundThread != 0 && foregroundThread != currentThread)
            {
                attachedForeground = NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
            }

            if (targetThread != 0 && targetThread != currentThread && targetThread != foregroundThread)
            {
                attachedTarget = NativeMethods.AttachThreadInput(currentThread, targetThread, true);
            }

            NativeMethods.BringWindowToTop(hwnd);
            NativeMethods.SetForegroundWindow(hwnd);
        }
        finally
        {
            if (attachedTarget)
            {
                NativeMethods.AttachThreadInput(currentThread, targetThread, false);
            }

            if (attachedForeground)
            {
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }
    }

    private static IntPtr ToHandle(long handle) => new(handle);
}
