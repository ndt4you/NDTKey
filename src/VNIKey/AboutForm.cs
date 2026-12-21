using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace VNIKey;

/// <summary>Hộp giới thiệu gọn, vẽ tay bằng GDI+ (không thêm thư viện).</summary>
internal sealed class AboutForm : Form
{
    private static readonly (string Key, string Text)[] Keys =
    {
        ("1", "sắc"), ("6", "â ê ô"),
        ("2", "huyền"), ("7", "ơ ư"),
        ("3", "hỏi"), ("8", "ă"),
        ("4", "ngã"), ("9", "đ"),
        ("5", "nặng"), ("0", "xóa dấu"),
    };

    private readonly Theme _t;
    private readonly string _version;
    private readonly Button _close;

    public AboutForm(Theme theme)
    {
        _t = theme;
        _version = (typeof(AboutForm).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "")
            .Split('+')[0];

        Text = "Giới thiệu VNIKey";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        BackColor = _t.Back;
        Font = Theme.UiFont(9f);
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;

        float s = DeviceDpi / 96f;
        ClientSize = new Size(S(340), S(360));

        _close = new Button
        {
            Text = "Đóng",
            FlatStyle = FlatStyle.Flat,
            BackColor = _t.Accent,
            ForeColor = _t.AccentFore,
            Font = Theme.UiFont(9f, FontStyle.Bold),
            Size = new Size(S(84), S(30)),
            Location = new Point(ClientSize.Width - S(24 + 84), ClientSize.Height - S(24 + 30)),
            Cursor = Cursors.Hand,
            TabIndex = 0,
        };
        _close.FlatAppearance.BorderSize = 0;
        _close.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(_t.Accent, 0.05f);
        _close.Click += (_, _) => Close();
        Controls.Add(_close);
        AcceptButton = _close;
        CancelButton = _close;

        // Kéo cửa sổ ở bất kỳ đâu
        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /*WM_NCLBUTTONDOWN*/, (IntPtr)2 /*HTCAPTION*/, IntPtr.Zero);
        };

        int S(float v) => (int)Math.Round(v * s);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
        _close.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        float s = DeviceDpi / 96f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using var fore = new SolidBrush(_t.Fore);
        using var muted = new SolidBrush(_t.Muted);
        using var title = new Font("Segoe UI", 15f, FontStyle.Bold);
        using var small = new Font("Segoe UI", 8.5f);
        using var body = new Font("Segoe UI", 9.5f);
        using var key = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var label = new Font("Segoe UI", 8f, FontStyle.Bold);

        // Viền mảnh (Windows 10 không bo góc)
        using (var border = new Pen(_t.Border))
            g.DrawRectangle(border, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

        // Đầu trang
        Theme.DrawBadge(g, new RectangleF(24 * s, 24 * s, 44 * s, 44 * s), "V", _t.Accent);
        g.DrawString("VNIKey", title, fore, 80 * s, 20 * s);
        g.DrawString($"Phiên bản {_version}  ·  VNI  ·  Unicode", small, muted, 82 * s, 50 * s);

        // Bảng phím
        float y0 = 90 * s;
        g.DrawString("CÁCH GÕ", label, muted, 24 * s, y0);
        float rowH = 26 * s, colW = 146 * s, x0 = 24 * s;
        for (int i = 0; i < Keys.Length; i++)
        {
            float x = x0 + (i % 2) * colW;
            float y = y0 + 22 * s + (i / 2) * rowH;
            float w = DrawKey(g, Keys[i].Key, key, x, y, s);
            g.DrawString(Keys[i].Text, body, fore, x + w + 8 * s, y + 1 * s);
        }

        // Phím tắt
        float hy = y0 + 22 * s + 5 * rowH + 10 * s;
        g.DrawString("BẬT / TẮT", label, muted, 24 * s, hy);
        float kx = 24 * s, ky = hy + 22 * s;
        foreach (var k in new[] { "Ctrl", "Shift", "Space" })
        {
            kx += DrawKey(g, k, key, kx, ky, s) + 4 * s;
        }
        g.DrawString("hoặc nhấp vào icon", body, muted, kx + 4 * s, ky + 1 * s);

        // Chân trang
        g.DrawString("Developed by @ndt4you", small, muted, 24 * s, ClientSize.Height - 24 * s - 22 * s);
    }

    /// <summary>Vẽ một phím dạng keycap, trả về độ rộng.</summary>
    private float DrawKey(Graphics g, string text, Font font, float x, float y, float s)
    {
        var size = g.MeasureString(text, font);
        float w = Math.Max(22 * s, size.Width + 10 * s), h = 22 * s;
        var r = new RectangleF(x, y, w, h);
        using (var path = Theme.Rounded(r, 4 * s))
        using (var fill = new SolidBrush(_t.Hover))
        using (var pen = new Pen(_t.Border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }
        using var brush = new SolidBrush(_t.Fore);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, r, sf);
        return w;
    }

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
