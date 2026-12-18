using System.Runtime.InteropServices;
using Hackathon.App.Ui;

namespace Hackathon.App;

/// <summary>Окно-сообщение в общем стиле: цветной значок и заголовок, текст и кнопки.</summary>
internal sealed class MessageForm : Form
{
    private const float Pad = 28f;
    private const float HeadH = 74f;
    private readonly string heading;
    private readonly string message;
    private readonly Color accent;
    private readonly float width0;
    private readonly float textHeight;

    /// <param name="width">Ширина окна в логических точках.</param>
    /// <param name="buttons">Кнопки слева направо; первая - кнопка по умолчанию (Enter), последняя - Esc.</param>
    public MessageForm(string heading, string message, Color accent, float width,
        params (string Text, DialogResult Result, ButtonKind Kind)[] buttons)
    {
        this.heading = heading;
        this.message = message;
        this.accent = accent;
        width0 = width;
        Text = L.T("Регистрация на хакатон", "Хакатонға тіркеу");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        Icon = Theme.AppIcon();
        DoubleBuffered = true;
        KeyPreview = true;

        // Шрифт задан в логических пикселях, поэтому высота текста сразу в логических точках.
        textHeight = Theme.MeasureHeight(message, Theme.Body(14), width0 - 2 * Pad);
        float height = HeadH + textHeight + 26 + 64;
        ClientSize = new Size(Theme.S(this, width0), Theme.S(this, height));

        int x = ClientSize.Width - Theme.S(this, Pad - 2);
        SoftButton? first = null, last = null;
        for (int i = buttons.Length - 1; i >= 0; i--)
        {
            var b = new SoftButton { Text = buttons[i].Text, Kind = buttons[i].Kind, DialogResult = buttons[i].Result, PadX = 20 };
            b.FitWidth();
            x -= b.Width;
            b.Location = new Point(x, ClientSize.Height - Theme.S(this, 18) - b.Height);
            x -= Theme.S(this, 10);
            Controls.Add(b);
            if (i == buttons.Length - 1) last = b;
            if (i == 0) first = b;
        }
        AcceptButton = first;
        CancelButton = last;
        Shown += (_, _) => first?.Focus();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.LightCaption(Handle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Theme.Begin(g, this);
        float w = ClientSize.Width / Theme.Scale(this), h = ClientSize.Height / Theme.Scale(this);
        Theme.Fill(g, new RectangleF(0, 0, w, 6), accent);
        string symbol = accent == Theme.Red ? "!" : accent == Theme.Orange ? "?" : "i";
        Theme.Badge(g, new RectangleF(Pad, 26, 34, 34), symbol, Theme.Tint(accent), Theme.Darker(accent), 17);
        Theme.Text(g, heading, Theme.Bold(19), Theme.Ink, new RectangleF(Pad + 46, 24, w - 2 * Pad - 46, 38));
        Theme.Paragraph(g, message, Theme.Body(14), Theme.Text2, new RectangleF(Pad, HeadH, w - 2 * Pad, textHeight + 8));
        Theme.Fill(g, new RectangleF(0, h - 64, w, 64), Theme.Back);
        Theme.Fill(g, new RectangleF(0, h - 64, w, 1), Theme.Frame);
    }
}

/// <summary>Вызовы Windows: цвет заголовка окна (Windows 11; на других версиях ничего не меняется).</summary>
internal static class Native
{
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Белый заголовок окна с тёмным текстом и сиреневой рамкой - в тон окну.</summary>
    public static void LightCaption(IntPtr hwnd)
    {
        int white = 0x00FFFFFF;                                                           // COLORREF: 0x00BBGGRR
        int ink = Theme.Ink.R | Theme.Ink.G << 8 | Theme.Ink.B << 16;
        int border = Theme.Frame.R | Theme.Frame.G << 8 | Theme.Frame.B << 16;
        DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref white, sizeof(int));
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref ink, sizeof(int));
    }
}
