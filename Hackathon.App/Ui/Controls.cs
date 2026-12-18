using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Hackathon.App.Ui;

/// <summary>Основа для элементов, которые рисуются целиком вручную (без мерцания, с прозрачным фоном).</summary>
internal abstract class PaintedControl : Control
{
    protected PaintedControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    protected float K => Theme.Scale(this);

    /// <summary>Размер в логических точках.</summary>
    protected float W => Width / K;
    protected float H => Height / K;

    protected int S(float logical) => Theme.S(this, logical);

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.Begin(e.Graphics, this);
        Draw(e.Graphics);
    }

    protected abstract void Draw(Graphics g);

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }
}

/// <summary>Вид кнопки.</summary>
internal enum ButtonKind
{
    /// <summary>Главное действие: переход фиолетовый - розовый, белый текст.</summary>
    Primary,
    /// <summary>Белая с тонкой рамкой и фиолетовым текстом.</summary>
    Outline,
    /// <summary>Бледно-розовая, красный текст (удаление).</summary>
    Danger,
    /// <summary>Зелёная (подтверждение, сохранение).</summary>
    Success,
    /// <summary>Прозрачная с белой рамкой - на цветном баннере.</summary>
    OnBanner,
    /// <summary>Белая с фиолетовым текстом - главная кнопка на баннере.</summary>
    BannerWhite
}

/// <summary>Скруглённая кнопка; при наведении светлеет, при нажатии чуть темнеет.</summary>
internal class SoftButton : PaintedControl, IButtonControl
{
    private bool hover;
    private bool pressed;

    public SoftButton()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Height = S(38);
    }

    [DefaultValue(ButtonKind.Outline)]
    public ButtonKind Kind { get; set; } = ButtonKind.Outline;

    [DefaultValue(14f)]
    public float FontPx { get; set; } = 14f;

    [DefaultValue(16f)]
    public float PadX { get; set; } = 16f;

    /// <summary>Значок перед текстом (символ шрифта), необязательно.</summary>
    public string Icon { get; set; } = "";

    public DialogResult DialogResult { get; set; }

    public void NotifyDefault(bool value) => Invalidate();

    public void PerformClick()
    {
        if (Enabled && Visible)
            OnClick(EventArgs.Empty);
    }

    private string Label => Icon.Length > 0 ? Icon + "  " + Text : Text;

    /// <summary>Ширина по тексту.</summary>
    public void FitWidth() => Width = S(Theme.Measure(Label, Theme.Bold(FontPx)) + 2 * PadX + 2);

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(1, 1, W - 2, H - 3);
        float radius = 10;
        Color text;
        if (!Enabled)
        {
            Theme.Round(g, r, radius, Kind is ButtonKind.OnBanner ? Color.FromArgb(40, Color.White) : Theme.Empty);
            text = Kind is ButtonKind.OnBanner ? Color.FromArgb(150, Color.White) : Theme.Faint;
        }
        else
        {
            switch (Kind)
            {
                case ButtonKind.Primary:
                    if (!pressed)
                        Theme.Round(g, new RectangleF(r.X + 4, r.Y + 5, r.Width - 8, r.Height - 2), radius, Color.FromArgb(50, Theme.Violet));
                    Theme.RoundGradient(g, r, radius, hover ? Theme.Wash(Theme.Violet, 0.12f) : Theme.Violet,
                        hover ? Theme.Wash(Theme.Rose, 0.12f) : Theme.Rose);
                    text = Color.White;
                    break;
                case ButtonKind.Success:
                    Theme.RoundGradient(g, r, radius, hover ? Theme.Wash(Theme.Green, 0.12f) : Theme.Green, Theme.GreenDark, 90f);
                    text = Color.White;
                    break;
                case ButtonKind.Danger:
                    Theme.Round(g, r, radius, hover ? Theme.Wash(Theme.Red, 0.8f) : Theme.Wash(Theme.Red, 0.9f));
                    text = Theme.Red;
                    break;
                case ButtonKind.OnBanner:
                    Theme.Round(g, r, radius, Color.FromArgb(hover ? 60 : 28, Color.White));
                    Theme.RoundBorder(g, r, radius, Color.FromArgb(130, Color.White));
                    text = Color.White;
                    break;
                case ButtonKind.BannerWhite:
                    Theme.Round(g, new RectangleF(r.X + 3, r.Y + 4, r.Width - 6, r.Height - 2), radius, Color.FromArgb(40, 0, 0, 0));
                    Theme.Round(g, r, radius, hover ? Theme.Wash(Theme.Violet, 0.92f) : Color.White);
                    text = Theme.VioletDark;
                    break;
                default:
                    Theme.Round(g, r, radius, hover ? Theme.Selected : Color.White);
                    Theme.RoundBorder(g, r, radius, Theme.Frame);
                    text = Theme.VioletDark;
                    break;
            }
            if (pressed)
                Theme.Round(g, r, radius, Color.FromArgb(25, 0, 0, 0));
        }
        Theme.Text(g, Label, Theme.Bold(FontPx), text, r, StringAlignment.Center);
        if (Focused && ShowFocusCues)
            Theme.RoundBorder(g, new RectangleF(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6), radius - 3,
                Kind is ButtonKind.Primary or ButtonKind.Success or ButtonKind.OnBanner ? Color.White : Theme.Violet);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = pressed = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Form? form = FindForm();
        if (form is not null && DialogResult != DialogResult.None)
            form.DialogResult = DialogResult;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
            PerformClick();
        base.OnKeyUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}

/// <summary>
/// Фишка-переключатель для фильтров и выбора в форме: скруглённая «таблетка».
/// Невыбранная - светлая с цветной точкой, выбранная - тёмная (или цветная, если задан CheckedFill).
/// Может показывать уровень (три кружка) после текста.
/// </summary>
internal sealed class Chip : PaintedControl
{
    private bool isChecked;
    private bool hover;

    public Chip()
    {
        Cursor = Cursors.Hand;
        Height = S(28);
    }

    /// <summary>Цвет точки перед текстом; пустой - без точки.</summary>
    public Color Dot { get; set; } = Color.Empty;

    /// <summary>Цвет выбранной фишки; по умолчанию - тёмный.</summary>
    public Color? CheckedFill { get; set; }

    /// <summary>Уровень 1-3: после текста рисуются кружки; 0 - только текст.</summary>
    public int Level { get; set; }

    public float FontPx { get; set; } = 12f;

    public bool Checked
    {
        get => isChecked;
        set { isChecked = value; Invalidate(); }
    }

    private float ContentWidth()
    {
        float w = Theme.Measure(Text, Theme.Semi(FontPx));
        if (!Dot.IsEmpty) w += 13;
        if (Level > 0) w += Theme.LevelWidth(7, 3) + (Text.Length > 0 ? 7 : 0);
        return w;
    }

    public void FitWidth() => Width = S(ContentWidth() + 24);

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(0.5f, 0.5f, W - 1, H - 1);
        Color fill = Checked ? CheckedFill ?? Theme.Ink : hover ? Theme.Selected : Theme.Soft;
        Theme.Round(g, r, r.Height / 2, fill);
        Color text = Checked ? Color.White : Theme.Text2;
        float x = r.X + (r.Width - ContentWidth()) / 2;
        if (!Dot.IsEmpty)
        {
            using var brush = new SolidBrush(Checked && CheckedFill is not null ? Color.White : Dot);
            g.FillEllipse(brush, x, r.Y + (r.Height - 8) / 2, 8, 8);
            x += 13;
        }
        Font font = Theme.Semi(FontPx);
        if (Text.Length > 0)
        {
            float tw = Theme.Measure(Text, font);
            Theme.Text(g, Text, font, text, new RectangleF(x, r.Y, tw + 4, r.Height));
            x += tw + 7;
        }
        if (Level > 0)
        {
            if (Checked)
            {
                for (int i = 0; i < 3; i++)
                {
                    using var brush = new SolidBrush(i < Level ? Color.White : Color.FromArgb(90, Color.White));
                    g.FillEllipse(brush, x + i * 10, r.Y + (r.Height - 7) / 2, 7, 7);
                }
            }
            else
            {
                Theme.Level(g, x, r.Y + (r.Height - 7) / 2, Level, 7, 3);
            }
        }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
}

/// <summary>Переключатель языка «RU | ҚАЗ» на баннере.</summary>
internal sealed class LangSwitch : PaintedControl
{
    private bool kz;

    public LangSwitch()
    {
        Cursor = Cursors.Hand;
        Size = new Size(S(96), S(38));
    }

    public event EventHandler? Changed;

    public bool Kz
    {
        get => kz;
        set { kz = value; Invalidate(); }
    }

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(1, 1, W - 2, H - 3);
        Theme.Round(g, r, 10, Color.FromArgb(40, Color.White));
        float half = r.Width / 2;
        var left = new RectangleF(r.X + 3, r.Y + 3, half - 3, r.Height - 6);
        var right = new RectangleF(r.X + half, r.Y + 3, half - 3, r.Height - 6);
        Theme.Round(g, kz ? right : left, 8, Color.White);
        Theme.Text(g, "RU", Theme.Bold(12), kz ? Color.White : Theme.VioletDark, left, StringAlignment.Center);
        Theme.Text(g, "ҚАЗ", Theme.Bold(12), kz ? Theme.VioletDark : Color.White, right, StringAlignment.Center);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        bool wantKz = e.X / K > W / 2;
        if (wantKz != kz)
        {
            Kz = wantKz;
            Changed?.Invoke(this, EventArgs.Empty);
        }
        base.OnMouseClick(e);
    }
}

/// <summary>Счётчик «− 4 +» для размера команды.</summary>
internal sealed class Stepper : PaintedControl
{
    private int value;

    public Stepper()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Size = new Size(S(124), S(40));
    }

    public event EventHandler? ValueChanged;

    public int Minimum { get; set; } = 1;
    public int Maximum { get; set; } = 9;

    public int Value
    {
        get => value;
        set
        {
            int v = Math.Clamp(value, Minimum, Maximum);
            if (v == this.value)
                return;
            this.value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private const float Cell = 34f;

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(0.5f, 0.5f, W - 1, H - 1);
        Theme.Round(g, r, 12, Theme.Soft);
        var minus = new RectangleF(r.X + 4, r.Y + 4, Cell, r.Height - 8);
        var plus = new RectangleF(r.Right - 4 - Cell, r.Y + 4, Cell, r.Height - 8);
        Theme.Round(g, minus, 9, Color.White);
        Theme.Round(g, plus, 9, Color.White);
        Theme.Text(g, "−", Theme.Bold(17), Value > Minimum ? Theme.VioletDark : Theme.Faint, minus, StringAlignment.Center);
        Theme.Text(g, "+", Theme.Bold(17), Value < Maximum ? Theme.VioletDark : Theme.Faint, plus, StringAlignment.Center);
        Theme.Text(g, Value.ToString(), Theme.Number(21), Theme.Ink, new RectangleF(minus.Right, r.Y, plus.X - minus.Right, r.Height),
            StringAlignment.Center);
        if (Focused && ShowFocusCues)
            Theme.RoundBorder(g, r, 12, Theme.Violet, 1.5f);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        float x = e.X / K;
        if (x < Cell + 6)
            Value--;
        else if (x > W - Cell - 6)
            Value++;
        base.OnMouseClick(e);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up) Value++;
        if (e.KeyCode == Keys.Down) Value--;
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}

/// <summary>Вкладки в белой «капсуле»: выбранная залита фиолетовым, у каждой счётчик.</summary>
internal sealed class TabStrip : PaintedControl
{
    private readonly List<(string Text, string Badge)> items = [];
    private int selected;

    public TabStrip()
    {
        Cursor = Cursors.Hand;
        Height = S(56);
    }

    public event EventHandler? SelectedChanged;

    public int SelectedIndex
    {
        get => selected;
        set
        {
            if (value == selected)
                return;
            selected = value;
            Invalidate();
            SelectedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetItems(params (string Text, string Badge)[] tabs)
    {
        items.Clear();
        items.AddRange(tabs);
        Width = S(PreferredW());
        Invalidate();
    }

    private float TabWidth(int i) => Theme.Measure(items[i].Text, Theme.Bold(14)) + Theme.Measure(items[i].Badge, Theme.Semi(12)) + 52;

    /// <summary>Ширина: вкладки + отступы карточки (5) + поле под тень (6 с каждой стороны).</summary>
    private float PreferredW() => 12 + 10 + Enumerable.Range(0, items.Count).Sum(TabWidth) + Math.Max(0, items.Count - 1) * 4;

    private IEnumerable<(RectangleF Rect, int Index)> TabRects()
    {
        float x = 11;
        for (int i = 0; i < items.Count; i++)
        {
            float w = TabWidth(i);
            yield return (new RectangleF(x, 9, w, H - 23), i);
            x += w + 4;
        }
    }

    protected override void Draw(Graphics g)
    {
        Theme.Card(g, new RectangleF(6, 4, W - 12, H - 14), radius: 12);
        foreach ((RectangleF r, int i) in TabRects())
        {
            bool on = i == selected;
            if (on)
            {
                Theme.Round(g, new RectangleF(r.X + 3, r.Y + 4, r.Width - 6, r.Height - 1), 9, Color.FromArgb(60, Theme.Violet));
                Theme.RoundGradient(g, r, 9, Theme.Violet, Theme.Purple);
            }
            Font font = Theme.Bold(14);
            float tw = Theme.Measure(items[i].Text, font);
            Theme.Text(g, items[i].Text, font, on ? Color.White : Theme.Text2, new RectangleF(r.X + 16, r.Y, tw + 4, r.Height));
            Font bf = Theme.Semi(12);
            float bw = Theme.Measure(items[i].Badge, bf) + 16;
            var badge = new RectangleF(r.X + 16 + tw + 8, r.Y + (r.Height - 20) / 2, bw, 20);
            Theme.Round(g, badge, 10, on ? Color.FromArgb(60, Color.White) : Theme.Selected);
            Theme.Text(g, items[i].Badge, bf, on ? Color.White : Theme.VioletDark, badge, StringAlignment.Center);
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        var p = new PointF(e.X / K, e.Y / K);
        foreach ((RectangleF r, int i) in TabRects())
            if (r.Contains(p))
                SelectedIndex = i;
        base.OnMouseClick(e);
    }
}

/// <summary>Подпись, нарисованная выбранным шрифтом (ширина - по тексту).</summary>
internal sealed class Caption : PaintedControl
{
    public Caption()
    {
        Height = S(22);
    }

    public Font LabelFont { get; set; } = Theme.Semi(11);
    public Color Color { get; set; } = Theme.Muted;

    public void FitWidth() => Width = S(Theme.Measure(Text, LabelFont) + 4);

    protected override void Draw(Graphics g) =>
        Theme.Text(g, Text, LabelFont, Color, new RectangleF(0, 0, W, H));
}

/// <summary>Белая карточка со скруглёнными углами и мягкой тенью; содержимое - внутри Padding.</summary>
internal class CardPanel : Panel
{
    /// <summary>Поле вокруг карточки под тень (логические точки): сбоку и сверху / снизу.</summary>
    public const float ShadowSide = 6f;
    public const float ShadowBottom = 10f;

    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    public float CornerRadius { get; set; } = Theme.Radius;

    /// <summary>Ставит отступ внутри карточки (логические точки, без учёта поля под тень).</summary>
    public void SetInner(float left, float top, float right, float bottom) =>
        Padding = new Padding(Theme.S(this, ShadowSide + left), Theme.S(this, ShadowSide + top),
            Theme.S(this, ShadowSide + right), Theme.S(this, ShadowBottom + bottom));

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Theme.Begin(e.Graphics, this);
        float k = Theme.Scale(this);
        Theme.Card(e.Graphics, new RectangleF(ShadowSide, ShadowSide, Width / k - 2 * ShadowSide, Height / k - ShadowSide - ShadowBottom),
            radius: CornerRadius);
    }
}

/// <summary>Рамка поля ввода: белая, скруглённая, тонкая серая линия; при ошибке - розовая.</summary>
internal sealed class FieldFrame : Panel
{
    private bool bad;
    private bool focused;

    public FieldFrame()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
    }

    /// <summary>Цвет внутри рамки (под полем ввода).</summary>
    public Color Inner => bad ? Theme.Wash(Theme.Red, 0.93f) : Color.White;

    public bool Bad
    {
        get => bad;
        set { if (bad != value) { bad = value; Invalidate(); } }
    }

    /// <summary>Кладёт поле ввода внутрь рамки и следит за его фокусом.</summary>
    public void Wrap(TextBox box, float leftPad = 12f)
    {
        box.BorderStyle = BorderStyle.None;
        box.Font = Theme.InputFont;
        box.BackColor = Inner;
        Controls.Add(box);
        box.SetBounds(Theme.S(this, leftPad), (Height - box.PreferredHeight) / 2, Width - Theme.S(this, leftPad + 10), box.PreferredHeight);
        box.Enter += (_, _) => { focused = true; Invalidate(); };
        box.Leave += (_, _) => { focused = false; Invalidate(); };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.Begin(e.Graphics, this);
        float k = Theme.Scale(this);
        var r = new RectangleF(0.75f, 0.75f, Width / k - 1.5f, Height / k - 1.5f);
        Theme.Round(e.Graphics, r, 10, Inner);
        Color line = bad ? Theme.Wash(Theme.Red, 0.4f) : focused ? Theme.Violet : Theme.Frame;
        Theme.RoundBorder(e.Graphics, r, 10, line, focused || bad ? 1.5f : 1f);
        foreach (Control c in Controls)
            if (c.BackColor != Inner) c.BackColor = Inner;
    }
}
