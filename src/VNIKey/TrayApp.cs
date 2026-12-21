using System.Drawing;

namespace VNIKey;

/// <summary>Ứng dụng chạy ở khay hệ thống: icon V/E, menu chuột phải.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly InputHook _hook = new();
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly Icon _iconV = Theme.MakeIcon("V", Theme.Red);
    private readonly Icon _iconE = Theme.MakeIcon("E", Color.FromArgb(0x6A, 0x6A, 0x6A));
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _header;
    private AboutForm? _about;

    public TrayApp()
    {
        _toggleItem = new ToolStripMenuItem("Gõ tiếng Việt", null, (_, _) => Toggle())
        {
            ShortcutKeyDisplayString = "Ctrl+Shift+Space",
        };
        _startupItem = new ToolStripMenuItem("Khởi động cùng Windows", null, (_, _) => ToggleStartup());
        _header = new ToolStripMenuItem
        {
            Font = Theme.UiFont(8.5f, FontStyle.Bold),
            Tag = ModernMenuRenderer.HeaderTag, // chỉ hiển thị, không bấm được
        };

        _menu = new ContextMenuStrip
        {
            Font = Theme.UiFont(9.5f),
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Padding = new Padding(2, 4, 2, 4),
            DropShadowEnabled = true,
        };
        _menu.Items.Add(_header);
        _menu.Items.Add(_toggleItem);
        _menu.Items.Add(_startupItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(new ToolStripMenuItem("Giới thiệu", null, (_, _) => ShowAbout()));
        _menu.Items.Add(new ToolStripMenuItem("Thoát", null, (_, _) => ExitThread()));
        foreach (ToolStripItem item in _menu.Items)
            if (item is ToolStripMenuItem && item != _header) item.Padding = new Padding(0, 4, 8, 4);
        _menu.Opening += (_, _) =>
        {
            var theme = Theme.Current(); // theo chế độ sáng/tối hiện tại
            _menu.Renderer = new ModernMenuRenderer(theme);
            _header.ForeColor = _hook.Enabled ? theme.Accent : theme.Muted;
            _header.Text = _hook.Enabled ? "VNIKey  ·  Tiếng Việt" : "VNIKey  ·  English";
            _startupItem.Checked = StartupTask.IsEnabled();
        };
        _menu.Closing += (_, e) =>
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked && _header.Selected) e.Cancel = true;
        };
        _menu.HandleCreated += (_, _) => Theme.RoundCorners(_menu.Handle, small: true);

        _tray = new NotifyIcon { ContextMenuStrip = _menu, Visible = true };
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Toggle(); };

        try { StartupTask.MigrateFromOldName(); } catch { /* không chặn việc khởi động */ }

        _hook.Enabled = Settings.VietnameseEnabled;
        _hook.ToggleRequested += Toggle;
        _hook.Install();
        UpdateUi();
    }

    private void Toggle()
    {
        _hook.Enabled = !_hook.Enabled;
        _hook.ResetWord();
        Settings.VietnameseEnabled = _hook.Enabled;
        UpdateUi();
    }

    private void UpdateUi()
    {
        bool on = _hook.Enabled;
        _tray.Icon = on ? _iconV : _iconE;
        _tray.Text = on ? "VNIKey - Tiếng Việt (VNI)" : "VNIKey - English";
        _toggleItem.Checked = on;
    }

    private void ToggleStartup()
    {
        bool ok;
        string error;
        if (StartupTask.IsEnabled())
            ok = StartupTask.Disable(out error);
        else
            ok = StartupTask.Enable(out error);

        if (!ok)
            MessageBox.Show("Không thay đổi được cài đặt khởi động:\n" + error, "VNIKey",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ShowAbout()
    {
        if (_about is { IsDisposed: false }) { _about.Activate(); return; }
        _about = new AboutForm(Theme.Current());
        _about.FormClosed += (_, _) => { _about.Dispose(); _about = null; };
        _about.Show();
    }

    protected override void ExitThreadCore()
    {
        _hook.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _iconV.Dispose();
        _iconE.Dispose();
        _about?.Close();
        base.ExitThreadCore();
    }
}
