using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace VNIKey;

/// <summary>Bảng màu phẳng, tự theo chế độ sáng/tối của Windows. Chỉ dùng GDI+ sẵn có, không thêm thư viện.</summary>
internal sealed class Theme
{
    public Color Back, Fore, Muted, Hover, Border, Separator, Accent, AccentFore, Off;

    public static readonly Color Red = Color.FromArgb(0xD6, 0x33, 0x33);

    public static Theme Current()
    {
        bool dark = false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            dark = key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch { /* mặc định giao diện sáng */ }

        return dark
            ? new Theme
            {
                Back = Color.FromArgb(0x2B, 0x2B, 0x2B), Fore = Color.FromArgb(0xF2, 0xF2, 0xF2),
                Muted = Color.FromArgb(0x9A, 0x9A, 0x9A), Hover = Color.FromArgb(0x3D, 0x3D, 0x3D),
                Border = Color.FromArgb(0x45, 0x45, 0x45), Separator = Color.FromArgb(0x40, 0x40, 0x40),
                Accent = Red, AccentFore = Color.White, Off = Color.FromArgb(0x6A, 0x6A, 0x6A),
            }
            : new Theme
            {
                Back = Color.FromArgb(0xF9, 0xF9, 0xF9), Fore = Color.FromArgb(0x1B, 0x1B, 0x1B),
                Muted = Color.FromArgb(0x70, 0x70, 0x70), Hover = Color.FromArgb(0xEA, 0xEA, 0xEA),
                Border = Color.FromArgb(0xDD, 0xDD, 0xDD), Separator = Color.FromArgb(0xE5, 0xE5, 0xE5),
                Accent = Red, AccentFore = Color.White, Off = Color.FromArgb(0x8A, 0x8A, 0x8A),
            };
    }

    public static Font UiFont(float pt, FontStyle style = FontStyle.Regular) => new("Segoe UI", pt, style);

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Vẽ biểu tượng: ô vuông bo góc có chữ ở giữa.</summary>
    public static void DrawBadge(Graphics g, RectangleF r, string text, Color back)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var path = Rounded(r, r.Width * 0.22f))
        using (var brush = new SolidBrush(back))
            g.FillPath(brush, path);
        using var font = new Font("Segoe UI", r.Height * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, Brushes.White, new RectangleF(r.X, r.Y + r.Height * 0.03f, r.Width, r.Height), sf);
    }

    public static Icon MakeIcon(string text, Color back)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            DrawBadge(g, new RectangleF(1, 1, 30, 30), text, back);
        }
        IntPtr h = bmp.GetHicon();
        var icon = (Icon)Icon.FromHandle(h).Clone();
        NativeMethods.DestroyIcon(h);
        return icon;
    }

    // ----- Bo góc cửa sổ trên Windows 11 (Windows 10 bỏ qua) -----
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static void RoundCorners(IntPtr hwnd, bool small = false)
    {
        int pref = small ? 3 : 2; // DWMWCP_ROUNDSMALL : DWMWCP_ROUND
        try { DwmSetWindowAttribute(hwnd, 33, ref pref, sizeof(int)); } catch { /* không hỗ trợ */ }
    }
}

/// <summary>Vẽ menu chuột phải kiểu phẳng, gọn.</summary>
internal sealed class ModernMenuRenderer : ToolStripRenderer
{
    public const string HeaderTag = "header";
    private readonly Theme _t;
    public ModernMenuRenderer(Theme t) => _t = t;

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var b = new SolidBrush(_t.Back);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var p = new Pen(_t.Border);
        var r = e.AffectedBounds;
        e.Graphics.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { /* cùng màu nền */ }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled || Equals(e.Item.Tag, HeaderTag)) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(4, 1, e.Item.Width - 8, e.Item.Height - 2);
        using var path = Theme.Rounded(r, 4);
        using var b = new SolidBrush(_t.Hover);
        g.FillPath(b, path);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        bool shortcut = e.Item is ToolStripMenuItem mi && e.Text == mi.ShortcutKeyDisplayString;
        if (!Equals(e.Item.Tag, HeaderTag)) // tiêu đề giữ màu riêng
            e.TextColor = !e.Item.Enabled || shortcut ? _t.Muted : _t.Fore;
        e.TextFormat |= TextFormatFlags.VerticalCenter;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var p = new Pen(_t.Separator);
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(p, 12, y, e.Item.Width - 12, y);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // Dấu tích mảnh màu nhấn
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = e.ImageRectangle;
        float s = r.Height / 16f;
        float x = r.X + r.Width / 2f - 6 * s, y = r.Y + r.Height / 2f;
        using var pen = new Pen(_t.Accent, 1.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + 4 * s, y + 4 * s), new PointF(x + 12 * s, y - 4.5f * s) });
    }
}
