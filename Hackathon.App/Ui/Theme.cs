using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Hackathon.Core;

namespace Hackathon.App.Ui;

/// <summary>
/// Оформление «мягкие карточки»: светло-сиреневый фон, белые скруглённые карточки с мягкой тенью,
/// фиолетово-розовый акцент и пастельные плашки. Все размеры задаются в логических точках (96 dpi);
/// элементы рисуют с масштабом <see cref="Begin"/>, поэтому окно одинаково выглядит при 100 % и 150 %.
/// </summary>
internal static class Theme
{
    public static readonly Color Back = Color.FromArgb(0xF3, 0xF1, 0xFA);
    public static readonly Color Ink = Color.FromArgb(0x24, 0x21, 0x3A);
    public static readonly Color Text2 = Color.FromArgb(0x57, 0x53, 0x6B);
    public static readonly Color Muted = Color.FromArgb(0x8A, 0x86, 0xA0);
    public static readonly Color Faint = Color.FromArgb(0xA9, 0xA5, 0xBB);
    public static readonly Color Line = Color.FromArgb(0xF0, 0xED, 0xF7);
    public static readonly Color Frame = Color.FromArgb(0xE1, 0xDD, 0xEE);
    public static readonly Color Soft = Color.FromArgb(0xF3, 0xF1, 0xFA);
    public static readonly Color Empty = Color.FromArgb(0xE4, 0xE1, 0xEE);
    public static readonly Color Selected = Color.FromArgb(0xF1, 0xED, 0xFF);

    public static readonly Color Violet = Color.FromArgb(0x6D, 0x5A, 0xE6);
    public static readonly Color VioletDark = Color.FromArgb(0x5B, 0x4B, 0xD8);
    public static readonly Color Purple = Color.FromArgb(0x8E, 0x62, 0xE6);
    public static readonly Color Rose = Color.FromArgb(0xE8, 0x79, 0xA8);

    public static readonly Color Blue = Color.FromArgb(0x4F, 0x7C, 0xF7);
    public static readonly Color Pink = Color.FromArgb(0xEC, 0x5F, 0x99);
    public static readonly Color Lilac = Color.FromArgb(0x9B, 0x6B, 0xF2);
    public static readonly Color Green = Color.FromArgb(0x1F, 0xB5, 0x8F);
    public static readonly Color GreenDark = Color.FromArgb(0x12, 0x7A, 0x61);
    public static readonly Color Orange = Color.FromArgb(0xE8, 0x9A, 0x2C);
    public static readonly Color Grey = Color.FromArgb(0x8F, 0x96, 0xA3);
    public static readonly Color Red = Color.FromArgb(0xD9, 0x46, 0x6A);

    private static readonly Color ShadowColor = Color.FromArgb(0x3B, 0x2F, 0x8A);
    private static readonly Color[] TeamColors = [Violet, Blue, Pink, Green, Orange];
    private static readonly Dictionary<(string, float, FontStyle), Font> Fonts = [];
    private static readonly Graphics MeasureGraphics = CreateMeasureGraphics();
    private static readonly string NumberFamily = Exists("Bahnschrift SemiBold") ? "Bahnschrift SemiBold" : "Segoe UI Semibold";

    /// <summary>Радиус скругления карточек, логические точки.</summary>
    public const float Radius = 16f;

    public static Color RoleColor(Role role) => role switch
    {
        Role.Backend => Blue,
        Role.Frontend => Pink,
        Role.Design => Lilac,
        _ => Green
    };

    public static Color StatusColor(RegistrationStatus status) => status switch
    {
        RegistrationStatus.Confirmed => Green,
        RegistrationStatus.Pending => Orange,
        _ => Grey
    };

    public static Color TeamColor(int number) => TeamColors[(number - 1) % TeamColors.Length];

    /// <summary>Цвет, смешанный с белым: k = 0 - исходный, 1 - белый.</summary>
    public static Color Wash(Color c, float k) => Color.FromArgb(
        (int)(c.R + (255 - c.R) * k), (int)(c.G + (255 - c.G) * k), (int)(c.B + (255 - c.B) * k));

    /// <summary>Светлый оттенок цвета для фона плашек.</summary>
    public static Color Tint(Color c) => Wash(c, 0.87f);

    // Шрифты в пикселях: при масштабировании Graphics они растут вместе с рамками.
    public static Font Bold(float px) => GetFont("Segoe UI", px, FontStyle.Bold);
    public static Font Semi(float px) => GetFont("Segoe UI Semibold", px, FontStyle.Regular);
    public static Font Body(float px) => GetFont("Segoe UI", px, FontStyle.Regular);
    public static Font Italic(float px) => GetFont("Segoe UI", px, FontStyle.Italic);
    public static Font Number(float px) => GetFont(NumberFamily, px, FontStyle.Regular);

    /// <summary>Шрифт в пунктах для стандартных полей ввода и таблицы (Windows сама учитывает масштаб).</summary>
    public static Font InputFont { get; } = new("Segoe UI", 10.5f);

    private static bool Exists(string family)
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name.Equals(family, StringComparison.OrdinalIgnoreCase));
    }

    private static Font GetFont(string family, float px, FontStyle style)
    {
        if (!Fonts.TryGetValue((family, px, style), out Font? font))
        {
            font = new Font(family, px, style, GraphicsUnit.Pixel);
            Fonts[(family, px, style)] = font;
        }
        return font;
    }

    private static Graphics CreateMeasureGraphics()
    {
        Graphics g = Graphics.FromImage(new Bitmap(1, 1));
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        return g;
    }

    /// <summary>Масштаб элемента: 1 при 96 dpi, 1,5 при 144 dpi.</summary>
    public static float Scale(Control c) => c.DeviceDpi / 96f;

    /// <summary>Логические точки в пиксели элемента.</summary>
    public static int S(Control c, float logical) => (int)Math.Round(logical * Scale(c));

    /// <summary>Готовит Graphics к рисованию в логических точках.</summary>
    public static void Begin(Graphics g, Control c)
    {
        float k = Scale(c);
        g.ScaleTransform(k, k);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
    }

    /// <summary>Ширина текста в логических точках.</summary>
    public static float Measure(string text, Font font)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        return MeasureGraphics.MeasureString(text, font, PointF.Empty, format).Width;
    }

    /// <summary>Высота многострочного текста при заданной ширине, логические точки.</summary>
    public static float MeasureHeight(string text, Font font, float width) =>
        MeasureGraphics.MeasureString(text, font, new SizeF(width, 10000), StringFormat.GenericTypographic).Height;

    public static void Fill(Graphics g, RectangleF r, Color color)
    {
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, r);
    }

    /// <summary>Скруглённый прямоугольник одним цветом.</summary>
    public static void Round(Graphics g, RectangleF r, float radius, Color fill)
    {
        if (r.Width <= 0 || r.Height <= 0)
            return;
        using GraphicsPath path = Rounded(r, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
    }

    /// <summary>Скруглённый прямоугольник с плавным переходом цвета.</summary>
    public static void RoundGradient(Graphics g, RectangleF r, float radius, Color from, Color to, float angle = 0f)
    {
        if (r.Width <= 0 || r.Height <= 0)
            return;
        using GraphicsPath path = Rounded(r, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
        using var brush = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), from, to, angle);
        g.FillPath(brush, path);
    }

    /// <summary>Рамка скруглённого прямоугольника.</summary>
    public static void RoundBorder(Graphics g, RectangleF r, float radius, Color color, float width = 1f)
    {
        using GraphicsPath path = Rounded(r, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
        using var pen = new Pen(color, width);
        g.DrawPath(pen, path);
    }

    /// <summary>Белая карточка с мягкой тенью (тень выходит за край на 6 точек, снизу на 10).</summary>
    public static void Card(Graphics g, RectangleF r, Color? fill = null, float radius = Radius)
    {
        for (int i = 6; i >= 1; i--)
        {
            var sr = new RectangleF(r.X - i + 1, r.Y - i + 4, r.Width + 2 * i - 2, r.Height + 2 * i - 2);
            Round(g, sr, radius + i, Color.FromArgb(5, ShadowColor));
        }
        Round(g, r, radius, fill ?? Color.White);
    }

    /// <summary>Текст в прямоугольнике; не помещается - многоточие.</summary>
    public static void Text(Graphics g, string text, Font font, Color color, RectangleF r,
        StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center, bool strike = false)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = h,
            LineAlignment = v,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces
        };
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, r, format);
        if (strike)
        {
            float w = Math.Min(Measure(text, font), r.Width);
            float x = h switch
            {
                StringAlignment.Center => r.X + (r.Width - w) / 2,
                StringAlignment.Far => r.Right - w,
                _ => r.X
            };
            using var pen = new Pen(color, 1.2f);
            float y = r.Y + r.Height / 2;
            g.DrawLine(pen, x, y, x + w, y);
        }
    }

    /// <summary>Многострочный текст с переносом по словам.</summary>
    public static void Paragraph(Graphics g, string text, Font font, Color color, RectangleF r)
    {
        using var format = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisWord };
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, r, format);
    }

    /// <summary>Уровень подготовки - три кружка, закрашено столько, каков уровень.</summary>
    public static void Level(Graphics g, float x, float y, int level, float size = 9f, float gap = 4f)
    {
        for (int i = 0; i < Participant.MaxLevel; i++)
        {
            var r = new RectangleF(x + i * (size + gap), y, size, size);
            if (i < level)
            {
                using var brush = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Violet, Rose, 45f);
                g.FillEllipse(brush, r);
            }
            else
            {
                using var brush = new SolidBrush(Empty);
                g.FillEllipse(brush, r);
            }
        }
    }

    public static float LevelWidth(float size = 9f, float gap = 4f) => Participant.MaxLevel * size + (Participant.MaxLevel - 1) * gap;

    /// <summary>Пастельная «таблетка» с цветной точкой: роль или статус. Возвращает ширину.</summary>
    public static float Pill(Graphics g, float x, float y, string text, Color color, bool strike = false,
        float height = 22f, float px = 12f)
    {
        Font font = Semi(px);
        float w = Measure(text, font) + 31;
        var r = new RectangleF(x, y, w, height);
        Round(g, r, height / 2, Tint(color));
        using (var dot = new SolidBrush(color))
            g.FillEllipse(dot, r.X + 10, r.Y + (height - 7) / 2, 7, 7);
        Text(g, text, font, Darker(color), new RectangleF(r.X + 22, r.Y, w - 26, height), strike: strike);
        return w;
    }

    public static float PillWidth(string text, float px = 12f) => Measure(text, Semi(px)) + 31;

    /// <summary>Чуть темнее цвета - для текста на светлой плашке.</summary>
    public static Color Darker(Color c) => Color.FromArgb((int)(c.R * 0.82), (int)(c.G * 0.82), (int)(c.B * 0.82));

    /// <summary>Кружок с инициалами в цвете роли.</summary>
    public static void Avatar(Graphics g, float x, float y, float size, string fullName, Color color)
    {
        var r = new RectangleF(x, y, size, size);
        using (var brush = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2),
                   color, Wash(color, 0.3f), 45f))
            g.FillEllipse(brush, r);
        Text(g, Initials(fullName), Bold(size * 0.37f), Color.White, new RectangleF(r.X, r.Y + 0.5f, r.Width, r.Height), StringAlignment.Center);
    }

    /// <summary>Первые буквы фамилии и имени: «Ахметов Тимур» - «АТ».</summary>
    public static string Initials(string fullName)
    {
        string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[1][..1]).ToUpperInvariant()
        };
    }

    /// <summary>Маленький круглый значок с символом (счётчики, подсказки).</summary>
    public static void Badge(Graphics g, RectangleF r, string symbol, Color fill, Color text, float px = 13f)
    {
        using (var brush = new SolidBrush(fill))
            g.FillEllipse(brush, r);
        Text(g, symbol, Bold(px), text, new RectangleF(r.X, r.Y + 0.5f, r.Width, r.Height), StringAlignment.Center);
    }

    /// <summary>Подпись раздела: мелкие заглавные серые буквы.</summary>
    public static void Caption(Graphics g, string text, RectangleF r, Color? color = null) =>
        Text(g, text.ToUpperInvariant(), Semi(11), color ?? Muted, r);

    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0.1f)
        {
            path.AddRectangle(r);
            return path;
        }
        float d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Значок программы: скруглённый квадрат с переходом фиолетовый - розовый и «&lt;/&gt;».</summary>
    public static Icon AppIcon()
    {
        using var bmp = new Bitmap(64, 64);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            RoundGradient(g, new RectangleF(2, 2, 60, 60), 16, Violet, Rose, 45f);
            Text(g, "</>", Bold(24), Color.White, new RectangleF(0, 0, 64, 62), StringAlignment.Center);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
