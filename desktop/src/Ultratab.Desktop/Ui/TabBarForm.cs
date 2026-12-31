using Ultratab.Core;
using Ultratab.Desktop.Native;

namespace Ultratab.Desktop.Ui;

internal sealed class TabBarForm : Form
{
    private const int BarHeight = 78;

    private static TabBarForm? _live;

    private readonly WindowGroup _group = new();
    private readonly WindowController _windows = new();
    private readonly FlowLayoutPanel _tabs = new();
    private readonly Label _status = new();
    private readonly Button _add = new();
    private readonly Button _remove = new();
    private readonly Button _minimize = new();
    private readonly Button _close = new();
    private readonly System.Windows.Forms.Timer _watch = new();
    private readonly NotifyIcon _tray = new();

    private NativeMethods.WinEventDelegate? _winEventProc;
    private IntPtr _destroyHook;
    private IntPtr _minimizeHook;
    private bool _applying;
    private bool _groupMinimized;
    private bool _released;
    private ScreenRect? _contentRect;

    public TabBarForm()
    {
        _live = this;

        Text = "Ultratab";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = true;
        TopMost = false;
        ClientSize = new Size(760, BarHeight);
        MinimumSize = new Size(480, BarHeight);
        MaximumSize = new Size(10000, BarHeight);
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(243, 243, 243);
        Padding = new Padding(1);

        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(40, 40, 1280, 800);
        Location = new Point(work.Left + 40, work.Top + 40);

        _tabs.Location = new Point(8, 8);
        _tabs.Size = new Size(400, 34);
        _tabs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _tabs.WrapContents = false;
        _tabs.AutoScroll = true;
        _tabs.BackColor = Color.FromArgb(243, 243, 243);

        _add.Text = "Add window";
        _add.Size = new Size(100, 30);
        _add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _add.Click += (_, _) => AddWindow();

        _remove.Text = "Remove tab";
        _remove.Size = new Size(100, 30);
        _remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _remove.Enabled = false;
        _remove.Click += (_, _) => RemoveActive();

        _minimize.Text = "—";
        _minimize.Size = new Size(32, 30);
        _minimize.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _minimize.Click += (_, _) => MinimizeGroup();

        _close.Text = "X";
        _close.Size = new Size(32, 30);
        _close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _close.Click += (_, _) => Close();

        _status.AutoSize = false;
        _status.Location = new Point(10, 46);
        _status.Size = new Size(740, 24);
        _status.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _status.Text = "Add a window that is already running. Dialogs stay outside the group.";

        Controls.Add(_tabs);
        Controls.Add(_add);
        Controls.Add(_remove);
        Controls.Add(_minimize);
        Controls.Add(_close);
        Controls.Add(_status);

        Resize += (_, _) => LayoutButtons();
        LayoutButtons();
        Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(180, 180, 180));
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        };

        MouseDown += BeginDrag;
        _status.MouseDown += BeginDrag;
        _tabs.MouseDown += BeginDrag;

        _watch.Interval = 250;
        _watch.Tick += (_, _) => WatchGroup();
        _watch.Start();

        _tray.Text = "Ultratab";
        _tray.Visible = true;
        _tray.Icon = SystemIcons.Application;
        _tray.ContextMenuStrip = BuildTrayMenu();
        _tray.DoubleClick += (_, _) => RestoreFromTray();

        FormClosing += OnFormClosing;
        HandleCreated += (_, _) => InstallHooks();
    }

    public static void RestoreAllGroupedWindows()
    {
        _live?.ReleaseGroup(restoreOriginalPlace: true);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_applying)
        {
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            MinimizeGroup();
        }
        else if (_groupMinimized && WindowState == FormWindowState.Normal)
        {
            RestoreGroup();
        }
    }

    private void LayoutButtons()
    {
        _close.Location = new Point(ClientSize.Width - 40, 8);
        _minimize.Location = new Point(ClientSize.Width - 76, 8);
        _remove.Location = new Point(ClientSize.Width - 182, 8);
        _add.Location = new Point(ClientSize.Width - 288, 8);
        _tabs.Width = Math.Max(120, ClientSize.Width - 304);
        _status.Width = Math.Max(120, ClientSize.Width - 20);
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show Ultratab", null, (_, _) => RestoreFromTray());
        menu.Items.Add("Show grouped windows", null, (_, _) => ShowGroupedWindowsForRecovery());
        menu.Items.Add("Exit", null, (_, _) => Close());
        return menu;
    }

    private void InstallHooks()
    {
        _winEventProc = OnWinEvent;
        _destroyHook = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_OBJECT_DESTROY,
            NativeMethods.EVENT_OBJECT_DESTROY,
            IntPtr.Zero,
            _winEventProc,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT);
        _minimizeHook = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_SYSTEM_MINIMIZESTART,
            NativeMethods.EVENT_SYSTEM_MINIMIZEEND,
            IntPtr.Zero,
            _winEventProc,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT);
    }

    private void OnWinEvent(
        IntPtr hWinEventHook,
        uint eventType,
        IntPtr hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        if (idObject != NativeMethods.OBJID_WINDOW || hwnd == IntPtr.Zero || IsDisposed)
        {
            return;
        }

        BeginInvoke(() => HandleWindowEvent(eventType, hwnd.ToInt64()));
    }

    private void HandleWindowEvent(uint eventType, long handle)
    {
        if (_released || _group.Find(handle) is null)
        {
            return;
        }

        if (eventType == NativeMethods.EVENT_OBJECT_DESTROY)
        {
            DropClosedWindow(handle);
            return;
        }

        if (_applying || _group.Active is null || _group.Active.Handle != handle)
        {
            return;
        }

        if (eventType == NativeMethods.EVENT_SYSTEM_MINIMIZESTART)
        {
            MinimizeGroup();
        }
        else if (eventType == NativeMethods.EVENT_SYSTEM_MINIMIZEEND && _groupMinimized)
        {
            RestoreGroup();
        }
    }

    private void AddWindow()
    {
        using var dialog = new AddWindowForm(Handle, _group.Members.Select(member => member.Handle));
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedWindow is null)
        {
            return;
        }

        var snapshot = dialog.SelectedWindow;
        var hadGroupRect = _contentRect is not null;
        var change = _group.Add(new GroupMember(snapshot.Handle, snapshot.Title, snapshot.ProcessName));
        if (change == GroupChange.Added)
        {
            _windows.Remember(snapshot.Handle);
        }

        ShowActiveWindow(placeOnGroupRect: hadGroupRect);
        RebuildTabs();
        SetStatus(_group.Members.Count + " window(s) in this group. The apps keep running. Dialogs stay outside the group.");
    }

    private void RemoveActive()
    {
        if (_group.Active is null)
        {
            return;
        }

        var handle = _group.Active.Handle;
        _group.Remove(handle);
        _windows.Release(handle, restoreOriginalPlace: true);

        if (_group.Active is not null)
        {
            ShowActiveWindow(placeOnGroupRect: true);
        }
        else
        {
            _contentRect = null;
        }

        RebuildTabs();
        SetStatus(_group.IsEmpty
            ? "The window left the group and is still open. Add another running window when you want."
            : "Removed from the group. The app is still running.");
    }

    private void SelectTab(long handle)
    {
        if (_group.Select(handle) == GroupChange.NotFound)
        {
            return;
        }

        ShowActiveWindow(placeOnGroupRect: true);
        RebuildTabs();
    }

    private void ShowActiveWindow(bool placeOnGroupRect)
    {
        if (_group.Active is null)
        {
            return;
        }

        _applying = true;
        try
        {
            var active = _group.Active.Handle;
            foreach (var member in _group.Members)
            {
                if (member.Handle != active)
                {
                    RememberContentRect(member.Handle);
                    _windows.Hide(member.Handle);
                }
            }

            _windows.ShowAndActivate(active);

            var work = WorkArea();
            if (_windows.IsMaximized(active))
            {
                TopMost = true;
                var bounds = _windows.GetBounds(active) ?? new ScreenRect(work.X, work.Y, Width, 640);
                ApplyTabBar(new ScreenRect(work.X, work.Y, Math.Max(bounds.Width, 480), BarHeight));
            }
            else
            {
                TopMost = false;
                if (placeOnGroupRect && _contentRect is not null)
                {
                    _windows.TryMove(active, _contentRect.Value);
                }

                var current = _windows.GetBounds(active) ?? new ScreenRect(Left, Bottom, 900, 640);
                var (tabBar, fitted) = GroupLayout.Fit(current, Height, work);
                if (fitted != current)
                {
                    _windows.TryMove(active, fitted);
                }

                _contentRect = fitted;
                ApplyTabBar(tabBar);
            }

            _windows.RaiseWithoutActivating(Handle);
            _windows.ShowAndActivate(active);
        }
        finally
        {
            _applying = false;
        }
    }

    private void RememberContentRect(long handle)
    {
        if (_windows.IsMaximized(handle) || _windows.IsMinimized(handle))
        {
            return;
        }

        var bounds = _windows.GetBounds(handle);
        if (bounds is not null && !bounds.Value.IsEmpty)
        {
            _contentRect = bounds;
        }
    }

    private void WatchGroup()
    {
        if (_released || _applying)
        {
            return;
        }

        foreach (var member in _group.Members.ToList())
        {
            if (!_windows.IsAlive(member.Handle))
            {
                DropClosedWindow(member.Handle);
                continue;
            }

            var title = _windows.ReadTitle(member.Handle);
            if (!string.Equals(title, member.Title, StringComparison.Ordinal))
            {
                _group.UpdateTitle(member.Handle, title);
                RebuildTabs();
            }
        }

        if (_group.Active is null || _groupMinimized)
        {
            return;
        }

        var active = _group.Active.Handle;
        if (_windows.IsMinimized(active))
        {
            MinimizeGroup();
            return;
        }

        FollowActiveWindow();
    }

    private void FollowActiveWindow()
    {
        if (_group.Active is null)
        {
            return;
        }

        var active = _group.Active.Handle;
        var bounds = _windows.GetBounds(active);
        if (bounds is null || bounds.Value.IsEmpty)
        {
            return;
        }

        _applying = true;
        try
        {
            var work = WorkArea();
            if (_windows.IsMaximized(active))
            {
                TopMost = true;
                ApplyTabBar(new ScreenRect(work.X, work.Y, Math.Max(bounds.Value.Width, 480), BarHeight));
            }
            else
            {
                TopMost = false;
                _contentRect = bounds;
                ApplyTabBar(GroupLayout.TabBarAbove(bounds.Value, Height, work));
            }

            _windows.RaiseWithoutActivating(Handle);
        }
        finally
        {
            _applying = false;
        }
    }

    private void MinimizeGroup()
    {
        if (_groupMinimized || _released)
        {
            return;
        }

        _applying = true;
        _groupMinimized = true;
        try
        {
            foreach (var member in _group.Members)
            {
                _windows.Minimize(member.Handle);
            }

            if (WindowState != FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Minimized;
            }
        }
        finally
        {
            _applying = false;
        }
    }

    private void RestoreGroup()
    {
        if (_released)
        {
            return;
        }

        _applying = true;
        _groupMinimized = false;
        try
        {
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            Show();
            foreach (var member in _group.Members)
            {
                if (_group.Active is null || member.Handle != _group.Active.Handle)
                {
                    _windows.Hide(member.Handle);
                }
            }

            if (_group.Active is not null)
            {
                _windows.ShowAndActivate(_group.Active.Handle);
            }
        }
        finally
        {
            _applying = false;
        }

        FollowActiveWindow();
    }

    private void DropClosedWindow(long handle)
    {
        if (_group.Find(handle) is null)
        {
            return;
        }

        _group.Remove(handle);
        _windows.Release(handle, restoreOriginalPlace: false);
        if (_group.Active is not null && !_groupMinimized)
        {
            ShowActiveWindow(placeOnGroupRect: true);
        }
        else if (_group.IsEmpty)
        {
            _contentRect = null;
        }

        RebuildTabs();
        SetStatus("A grouped window closed. Ultratab removed its tab.");
    }

    private void RebuildTabs()
    {
        _tabs.SuspendLayout();
        _tabs.Controls.Clear();
        foreach (var member in _group.Members)
        {
            var selected = _group.Active is not null && _group.Active.Handle == member.Handle;
            var button = new Button
            {
                Text = member.TabLabel,
                AutoSize = true,
                Height = 30,
                Padding = new Padding(8, 2, 8, 2),
                FlatStyle = FlatStyle.Flat,
                BackColor = selected ? Color.White : Color.FromArgb(230, 230, 230),
                Tag = member.Handle,
            };
            button.FlatAppearance.BorderColor = selected
                ? Color.FromArgb(0, 99, 177)
                : Color.FromArgb(200, 200, 200);
            button.Click += (_, _) => SelectTab((long)button.Tag!);
            _tabs.Controls.Add(button);
        }

        _tabs.ResumeLayout();
        _remove.Enabled = _group.Active is not null;
    }

    private void ApplyTabBar(ScreenRect tabBar)
    {
        var width = Math.Max(tabBar.Width, 480);
        if (Left == tabBar.X && Top == tabBar.Y && Width == width)
        {
            return;
        }

        Bounds = new Rectangle(tabBar.X, tabBar.Y, width, BarHeight);
    }

    private void BeginDrag(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var previous = new ScreenRect(Left, Top, Width, Height);
        NativeMethods.ReleaseCapture();
        NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero);

        if (_group.Active is null || _windows.IsMaximized(_group.Active.Handle))
        {
            return;
        }

        var next = new ScreenRect(Left, Top, Width, Height);
        var window = _windows.GetBounds(_group.Active.Handle);
        if (window is null)
        {
            return;
        }

        var moved = GroupLayout.MoveWindowWithTabBar(window.Value, previous, next);
        _applying = true;
        try
        {
            _windows.TryMove(_group.Active.Handle, moved);
            _contentRect = moved;
        }
        finally
        {
            _applying = false;
        }
    }

    private void RestoreFromTray()
    {
        Show();
        if (_groupMinimized)
        {
            RestoreGroup();
        }
        else
        {
            WindowState = FormWindowState.Normal;
            Activate();
        }
    }

    private void ShowGroupedWindowsForRecovery()
    {
        foreach (var handle in _windows.SavedHandles)
        {
            _windows.ShowAndActivate(handle);
        }

        SetStatus("Grouped windows are visible again. Click a tab to switch, or remove a tab to ungroup.");
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        ReleaseGroup(restoreOriginalPlace: true);
    }

    private void ReleaseGroup(bool restoreOriginalPlace)
    {
        if (_released)
        {
            return;
        }

        _released = true;
        _watch.Stop();
        if (_destroyHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_destroyHook);
            _destroyHook = IntPtr.Zero;
        }

        if (_minimizeHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_minimizeHook);
            _minimizeHook = IntPtr.Zero;
        }

        _windows.ReleaseAll(restoreOriginalPlace);
        _tray.Visible = false;
        _tray.Dispose();
        if (ReferenceEquals(_live, this))
        {
            _live = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ReleaseGroup(restoreOriginalPlace: true);
            _watch.Dispose();
        }

        base.Dispose(disposing);
    }

    private ScreenRect WorkArea()
    {
        var area = Screen.FromHandle(Handle).WorkingArea;
        return new ScreenRect(area.X, area.Y, area.Width, area.Height);
    }

    private void SetStatus(string text) => _status.Text = text;
}
