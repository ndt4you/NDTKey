using System.Drawing;
using System.Drawing.Text;

namespace VNIKey;

/// <summary>Ứng dụng chạy ở khay hệ thống: icon V/E, menu chuột phải.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly InputHook _hook = new();
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly Icon _iconV = MakeIcon("V", Color.FromArgb(0xD3, 0x2F, 0x2F));
    private readonly Icon _iconE = MakeIcon("E", Color.FromArgb(0x55, 0x55, 0x55));

    public TrayApp()
    {
        _toggleItem = new ToolStripMenuItem("Gõ tiếng Việt", null, (_, _) => Toggle())
        {
            ShortcutKeyDisplayString = "Ctrl+Shift+Space",
        };
        _startupItem = new ToolStripMenuItem("Khởi động cùng Windows (quyền admin)", null, (_, _) => ToggleStartup());

        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripMenuItem("Giới thiệu", null, (_, _) => ShowAbout()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Thoát", null, (_, _) => ExitThread()));
        menu.Opening += (_, _) => _startupItem.Checked = StartupTask.IsEnabled();

        _tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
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

    private static void ShowAbout() =>
        MessageBox.Show(
            "VNIKey " + Application.ProductVersion.Split('+')[0] + "\nBộ gõ tiếng Việt kiểu VNI, bảng mã Unicode.\n\n" +
            "1 sắc   2 huyền   3 hỏi   4 ngã   5 nặng\n" +
            "6 mũ (â ê ô)   7 móc (ơ ư)   8 trăng (ă)   9 đ   0 xóa dấu\n\n" +
            "Ctrl+Shift+Space hoặc nhấp chuột trái vào icon để bật/tắt.\n\n" +
            "Developed by @ndt4you",
            "VNIKey", MessageBoxButtons.OK, MessageBoxIcon.Information);

    private static Icon MakeIcon(string text, Color background)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(background);
            g.FillRectangle(brush, 1, 1, 30, 30);
            using var font = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel);
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, Brushes.White, (32 - size.Width) / 2, (32 - size.Height) / 2);
        }
        IntPtr h = bmp.GetHicon();
        var icon = (Icon)Icon.FromHandle(h).Clone();
        NativeMethods.DestroyIcon(h);
        return icon;
    }

    protected override void ExitThreadCore()
    {
        _hook.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _iconV.Dispose();
        _iconE.Dispose();
        base.ExitThreadCore();
    }
}
