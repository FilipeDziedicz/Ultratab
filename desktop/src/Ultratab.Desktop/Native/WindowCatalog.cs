using System.Diagnostics;
using System.Text;
using Ultratab.Core;

namespace Ultratab.Desktop.Native;

internal static class WindowCatalog
{
    public static IReadOnlyList<WindowSnapshot> ListTopLevelWindows(IntPtr selfHandle)
    {
        var windows = new List<WindowSnapshot>();
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            var snapshot = Read(hwnd, selfHandle);
            if (snapshot is not null)
            {
                windows.Add(snapshot);
            }

            return true;
        }, IntPtr.Zero);

        return windows
            .OrderBy(window => window.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(window => window.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<WindowSnapshot> ListJoinableWindows(IntPtr selfHandle)
    {
        return ListTopLevelWindows(selfHandle)
            .Where(window => WindowEligibility.CanJoinGroup(window, out _))
            .ToList();
    }

    public static WindowSnapshot? Read(IntPtr hwnd, IntPtr selfHandle)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
        {
            return null;
        }

        var minimized = NativeMethods.IsIconic(hwnd);
        var visible = NativeMethods.IsWindowVisible(hwnd);
        if (!visible && !minimized)
        {
            return null;
        }

        if (!NativeMethods.GetWindowRect(hwnd, out var rect))
        {
            return null;
        }

        var title = ReadTitle(hwnd);
        var className = ReadClassName(hwnd);
        var exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        var owner = NativeMethods.GetWindow(hwnd, NativeMethods.GW_OWNER);

        return new WindowSnapshot
        {
            Handle = hwnd.ToInt64(),
            Title = title,
            ProcessName = ReadProcessName(hwnd),
            ClassName = className,
            Visible = visible,
            Minimized = minimized,
            Cloaked = IsCloaked(hwnd),
            ToolWindow = (exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0,
            NoActivate = (exStyle & NativeMethods.WS_EX_NOACTIVATE) != 0,
            HasOwner = owner != IntPtr.Zero,
            IsSelf = hwnd == selfHandle,
            Width = Math.Max(rect.Width, 0),
            Height = Math.Max(rect.Height, 0),
        };
    }

    public static string ReadTitle(IntPtr hwnd)
    {
        var length = NativeMethods.GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return "";
        }

        var builder = new StringBuilder(length + 1);
        NativeMethods.GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    public static string ReadClassName(IntPtr hwnd)
    {
        var builder = new StringBuilder(256);
        NativeMethods.GetClassName(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    public static string ReadProcessName(IntPtr hwnd)
    {
        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == 0)
        {
            return "app";
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return "app";
        }
    }

    private static bool IsCloaked(IntPtr hwnd)
    {
        var result = NativeMethods.DwmGetWindowAttribute(
            hwnd,
            NativeMethods.DWMWA_CLOAKED,
            out var cloaked,
            sizeof(int));
        return result == 0 && cloaked != 0;
    }
}
