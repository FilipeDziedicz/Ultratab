using Ultratab.Core;
using Ultratab.Desktop.Native;

namespace Ultratab.Desktop.Ui;

internal sealed class AddWindowForm : Form
{
    private readonly ListBox _list = new();
    private readonly Label _hint = new();
    private readonly Button _refresh = new();
    private readonly Button _add = new();
    private readonly Button _cancel = new();
    private readonly IntPtr _selfHandle;
    private readonly HashSet<long> _alreadyGrouped;

    public AddWindowForm(IntPtr selfHandle, IEnumerable<long> alreadyGrouped)
    {
        _selfHandle = selfHandle;
        _alreadyGrouped = alreadyGrouped.ToHashSet();

        Text = "Add a running window";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(520, 420);
        Font = new Font("Segoe UI", 9F);

        _hint.AutoSize = false;
        _hint.Location = new Point(12, 12);
        _hint.Size = new Size(496, 48);
        _hint.Text = "Pick a window that is already open. Chrome is added as one whole window. Dialogs and small tool windows are left out of this list.";

        _list.Location = new Point(12, 68);
        _list.Size = new Size(496, 292);
        _list.DisplayMember = nameof(WindowChoice.Label);
        _list.DoubleClick += (_, _) => AcceptSelection();

        _refresh.Text = "Refresh";
        _refresh.Location = new Point(12, 372);
        _refresh.Size = new Size(90, 32);
        _refresh.Click += (_, _) => LoadWindows();

        _add.Text = "Add window";
        _add.Location = new Point(312, 372);
        _add.Size = new Size(110, 32);
        _add.Click += (_, _) => AcceptSelection();

        _cancel.Text = "Cancel";
        _cancel.Location = new Point(428, 372);
        _cancel.Size = new Size(80, 32);
        _cancel.DialogResult = DialogResult.Cancel;

        AcceptButton = _add;
        CancelButton = _cancel;
        Controls.AddRange(new Control[] { _hint, _list, _refresh, _add, _cancel });

        LoadWindows();
    }

    public WindowSnapshot? SelectedWindow { get; private set; }

    private void LoadWindows()
    {
        _list.Items.Clear();
        foreach (var window in WindowCatalog.ListJoinableWindows(_selfHandle))
        {
            if (_alreadyGrouped.Contains(window.Handle))
            {
                continue;
            }

            _list.Items.Add(new WindowChoice(window));
        }

        if (_list.Items.Count == 0)
        {
            _hint.Text = "No eligible windows are open. Open Chrome or another app, then click Refresh. Dialogs stay outside the group.";
        }
        else
        {
            _hint.Text = "Pick a window that is already open. Chrome is added as one whole window. Dialogs and small tool windows are left out of this list.";
            _list.SelectedIndex = 0;
        }
    }

    private void AcceptSelection()
    {
        if (_list.SelectedItem is not WindowChoice choice)
        {
            return;
        }

        SelectedWindow = choice.Window;
        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed class WindowChoice
    {
        public WindowChoice(WindowSnapshot window)
        {
            Window = window;
            var process = string.IsNullOrWhiteSpace(window.ProcessName) ? "app" : window.ProcessName;
            Label = window.Title + "  —  " + process;
        }

        public WindowSnapshot Window { get; }
        public string Label { get; }
    }
}
