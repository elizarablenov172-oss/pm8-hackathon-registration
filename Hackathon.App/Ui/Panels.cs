using System.Drawing.Drawing2D;
using Hackathon.Core;

namespace Hackathon.App.Ui;

/// <summary>Баннер вверху окна: переход фиолетовый - розовый, значок, название; справа - кнопки.</summary>
internal sealed class HeaderBar : PaintedControl
{
    /// <summary>Высота самого баннера (без поля под тень), логические точки.</summary>
    public const float BannerH = 92f;

    public HeaderBar()
    {
        Height = S(BannerH + 14);
    }

    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";

    /// <summary>Элементы справа; порядок - слева направо.</summary>
    public List<Control> RightControls { get; } = [];

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int x = Width - S(6 + 22);
        for (int i = RightControls.Count - 1; i >= 0; i--)
        {
            Control c = RightControls[i];
            x -= c.Width;
            c.Location = new Point(x, S(4) + (S(BannerH) - c.Height) / 2);
            x -= S(12);
        }
    }

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(6, 4, W - 12, BannerH);
        Theme.Round(g, new RectangleF(r.X + 24, r.Y + 14, r.Width - 48, r.Height - 6), 18, Color.FromArgb(28, Theme.Violet));
        Theme.Round(g, new RectangleF(r.X + 14, r.Y + 8, r.Width - 28, r.Height - 2), 18, Color.FromArgb(22, Theme.Violet));
        using (GraphicsPath path = Theme.Rounded(r, 18))
        {
            using var brush = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y, r.Width + 2, r.Height), Theme.VioletDark, Theme.Rose, 15f);
            brush.InterpolationColors = new ColorBlend
            {
                Colors = [Theme.VioletDark, Theme.Purple, Theme.Rose],
                Positions = [0f, 0.45f, 1f]
            };
            g.FillPath(brush, path);

            // Два прозрачных круга для глубины - обрезаются по краю баннера.
            GraphicsState state = g.Save();
            g.SetClip(path);
            using var light = new SolidBrush(Color.FromArgb(20, Color.White));
            g.FillEllipse(light, r.Right - 470, r.Y - 60, 180, 180);
            g.FillEllipse(light, r.Right - 330, r.Bottom - 60, 220, 220);
            g.Restore(state);
        }

        var logo = new RectangleF(r.X + 22, r.Y + (BannerH - 52) / 2, 52, 52);
        Theme.Round(g, logo, 14, Color.FromArgb(40, Color.White));
        Theme.RoundBorder(g, logo, 14, Color.FromArgb(90, Color.White));
        Theme.Text(g, "</>", Theme.Bold(18), Color.White, logo, StringAlignment.Center);

        float left = logo.Right + 16;
        float rightEdge = RightControls.Count > 0 ? RightControls[0].Left / K - 16 : W;
        Theme.Text(g, Title, Theme.Bold(24), Color.White, new RectangleF(left, r.Y + 16, rightEdge - left, 36));
        Theme.Text(g, Subtitle, Theme.Body(13), Color.FromArgb(220, Color.White), new RectangleF(left, r.Y + 52, rightEdge - left, 22));
    }
}

/// <summary>Строка-подсказка: что делать на этой вкладке.</summary>
internal sealed class HintBar : PaintedControl
{
    public HintBar()
    {
        Height = S(56);
    }

    public string Title { get; set; } = "";

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(6, 4, W - 12, H - 14);
        Theme.Card(g, r, radius: 12);
        Theme.Badge(g, new RectangleF(r.X + 14, r.Y + (r.Height - 24) / 2, 24, 24), "i", Theme.Selected, Theme.VioletDark);
        float x = r.X + 50, w = r.Right - 14 - x;
        Font bold = Theme.Bold(13), body = Theme.Body(13);
        float tw = Theme.Measure(Title + " ", bold);
        // Первая строка начинается после жирного заголовка: отступ пробелами той же ширины.
        string pad = "";
        while (Theme.Measure(pad, body) < tw) pad += " ";
        float textH = Theme.MeasureHeight(pad + Text, body, w);
        float top = r.Y + (r.Height - Math.Min(textH, 36)) / 2;
        Theme.Text(g, Title, bold, Theme.Ink, new RectangleF(x, top - 0.5f, tw + 2, 18), v: StringAlignment.Near);
        Theme.Paragraph(g, pad + Text, body, Theme.Text2, new RectangleF(x, top, w, 40));
    }
}

/// <summary>Белая строка состояния внизу окна.</summary>
internal sealed class FooterBar : PaintedControl
{
    public FooterBar()
    {
        BackColor = Color.White;
        Height = S(30);
    }

    /// <summary>Пары «подпись - значение»; значение выделено. Пустая подпись - только значение.</summary>
    public List<(string Label, string Value)> Items { get; } = [];

    /// <summary>Короткое сообщение зелёным (например, «сохранено»).</summary>
    public string Flash { get; set; } = "";

    public string RightText { get; set; } = "";

    /// <summary>Справа показывать расшифровку уровней (кружки).</summary>
    public bool LevelLegend { get; set; }

    public string LevelCaption { get; set; } = "";
    public string[] LevelNames { get; set; } = ["", "", ""];

    protected override void Draw(Graphics g)
    {
        Theme.Fill(g, new RectangleF(0, 0, W, H), Color.White);
        Theme.Fill(g, new RectangleF(0, 0, W, 1), Theme.Frame);
        Font font = Theme.Body(12), bold = Theme.Bold(12);
        float x = 22;
        foreach ((string label, string value) in Items)
        {
            if (label.Length == 0)
            {
                float w0 = Theme.Measure(value, font);
                Theme.Text(g, value, font, Theme.Muted, new RectangleF(x, 0, w0 + 4, H));
                x += w0 + 22;
                continue;
            }
            float lw = Theme.Measure(label + " ", font);
            float vw = Theme.Measure(value, bold);
            Theme.Text(g, label + " ", font, Theme.Muted, new RectangleF(x, 0, lw + 2, H));
            Theme.Text(g, value, bold, Theme.VioletDark, new RectangleF(x + lw, 0, vw + 4, H));
            x += lw + vw + 22;
        }
        if (Flash.Length > 0)
            Theme.Text(g, Flash, bold, Theme.GreenDark, new RectangleF(x, 0, Theme.Measure(Flash, bold) + 4, H));

        float right = W - 22;
        if (LevelLegend)
        {
            for (int level = Participant.MaxLevel; level >= Participant.MinLevel; level--)
            {
                string name = LevelNames[level - 1];
                float nw = Theme.Measure(name, font);
                right -= nw;
                Theme.Text(g, name, font, Theme.Muted, new RectangleF(right, 0, nw + 4, H));
                right -= Theme.LevelWidth(7, 2) + 5;
                Theme.Level(g, right, (H - 7) / 2, level, 7, 2);
                right -= 16;
            }
            float cw = Theme.Measure(LevelCaption, font);
            Theme.Text(g, LevelCaption, font, Theme.Muted, new RectangleF(right - cw + 8, 0, cw + 4, H));
        }
        else if (RightText.Length > 0)
        {
            float rw = Theme.Measure(RightText, font);
            Theme.Text(g, RightText, font, Theme.Muted, new RectangleF(right - rw, 0, rw + 4, H));
        }
    }
}

/// <summary>
/// Правая колонка вкладки «Заявки»: счётчики по статусам, кольцо ролей и карточка выбранной заявки
/// с кнопками «Подтвердить», «Изменить», «Удалить».
/// </summary>
internal sealed class SideBoard : PaintedControl
{
    private const float StatsH = 84f;
    private const float DonutTop = StatsH + 14;
    private const float DonutH = 116f;
    private const float DetailTop = DonutTop + DonutH + 14;
    private const float DetailPad = 16f;
    private const float RowH = 30f;
    private const float ConfirmY = 252f;

    public SideBoard(SoftButton confirm, SoftButton edit, SoftButton delete)
    {
        ConfirmButton = confirm;
        EditButton = edit;
        DeleteButton = delete;
        Controls.Add(confirm);
        Controls.Add(edit);
        Controls.Add(delete);
    }

    public SoftButton ConfirmButton { get; }
    public SoftButton EditButton { get; }
    public SoftButton DeleteButton { get; }

    public Dictionary<RegistrationStatus, int> Counts { get; set; } = [];
    public Dictionary<Role, int> RoleCounts { get; set; } = [];
    public Participant? Selected { get; set; }

    /// <summary>Строка «Команда» выбранной заявки и признак «серым» (без команды / ждёт ответа).</summary>
    public string TeamText { get; set; } = "";
    public bool TeamMuted { get; set; }

    private RectangleF DetailRect => new(6, DetailTop, W - 12, H - 10 - DetailTop);

    public void Refresh(Dictionary<RegistrationStatus, int> counts, Dictionary<Role, int> roles, Participant? selected)
    {
        Counts = counts;
        RoleCounts = roles;
        Selected = selected;
        EditButton.Visible = DeleteButton.Visible = selected is not null;
        ConfirmButton.Visible = selected is not null && selected.Status != RegistrationStatus.Confirmed;
        PerformLayout();
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        RectangleF d = DetailRect;
        int left = S(d.X + DetailPad);
        int right = S(d.Right - DetailPad);
        int bottom = S(d.Bottom - DetailPad);
        int gap = S(10);
        int half = (right - left - gap) / 2;
        EditButton.SetBounds(left, bottom - EditButton.Height, half, EditButton.Height);
        DeleteButton.SetBounds(left + half + gap, bottom - DeleteButton.Height, right - left - half - gap, DeleteButton.Height);
        ConfirmButton.SetBounds(left, S(d.Y + ConfirmY), right - left, ConfirmButton.Height);
    }

    protected override void Draw(Graphics g)
    {
        float inner = W - 12;

        // Три счётчика по статусам.
        float bw = (inner - 2 * 10) / 3;
        RegistrationStatus[] order = [RegistrationStatus.Confirmed, RegistrationStatus.Pending, RegistrationStatus.Cancelled];
        string[] icons = ["✓", "…", "✕"];
        for (int i = 0; i < 3; i++)
        {
            var r = new RectangleF(6 + i * (bw + 10), 4, bw, StatsH - 4);
            Theme.Card(g, r, radius: 14);
            Theme.Badge(g, new RectangleF(r.X + 12, r.Y + 12, 22, 22), icons[i], Theme.StatusColor(order[i]), Color.White, 12);
            Counts.TryGetValue(order[i], out int n);
            Theme.Text(g, n.ToString(), Theme.Number(24), Theme.Ink, new RectangleF(r.X + 40, r.Y + 8, r.Width - 44, 30));
            Theme.Text(g, StatusCountLabel(order[i]), Theme.Body(11), Theme.Muted, new RectangleF(r.X + 10, r.Y + 46, r.Width - 12, 20));
        }

        DrawDonut(g, new RectangleF(6, DonutTop, inner, DonutH));
        DrawDetail(g, DetailRect);
    }

    private static string StatusCountLabel(RegistrationStatus status) => status switch
    {
        RegistrationStatus.Confirmed => L.T("подтверждены", "расталды"),
        RegistrationStatus.Pending => L.T("ждут", "күтуде"),
        _ => L.T("отменены", "бас тартты")
    };

    /// <summary>Кольцо: доли ролей среди подтверждённых, в центре - их число.</summary>
    private void DrawDonut(Graphics g, RectangleF card)
    {
        Theme.Card(g, card, radius: 14);
        int total = RoleCounts.Values.Sum();
        float size = 84;
        var ring = new RectangleF(card.X + 18 + 6, card.Y + (card.Height - size) / 2 + 6, size - 12, size - 12);
        using (var track = new Pen(Theme.Soft, 12f))
            g.DrawEllipse(track, ring);
        float angle = -90;
        foreach (Role role in Enum.GetValues<Role>())
        {
            RoleCounts.TryGetValue(role, out int n);
            if (n == 0 || total == 0)
                continue;
            float sweep = 360f * n / total;
            using var pen = new Pen(Theme.RoleColor(role), 12f);
            g.DrawArc(pen, ring, angle, sweep);
            angle += sweep;
        }
        Theme.Text(g, total.ToString(), Theme.Number(20), Theme.Ink, new RectangleF(ring.X, ring.Y + ring.Height / 2 - 18, ring.Width, 24),
            StringAlignment.Center);
        Theme.Text(g, L.T("в команды", "командаға"), Theme.Body(9), Theme.Muted,
            new RectangleF(ring.X - 4, ring.Y + ring.Height / 2 + 4, ring.Width + 8, 14), StringAlignment.Center);

        float x = card.X + 18 + size + 14, w = card.Right - 16 - x;
        Theme.Caption(g, L.T("Роли подтверждённых", "Расталғандар рөлі"), new RectangleF(x, card.Y + 10, w, 18));
        float y = card.Y + 32;
        foreach (Role role in Enum.GetValues<Role>())
        {
            RoleCounts.TryGetValue(role, out int n);
            Theme.Round(g, new RectangleF(x, y + 5, 10, 10), 3, Theme.RoleColor(role));
            Theme.Text(g, L.Role(role), Theme.Body(13), Theme.Ink, new RectangleF(x + 17, y, w - 40, 20));
            Theme.Text(g, n.ToString(), Theme.Number(14), Theme.Ink, new RectangleF(x + w - 30, y, 30, 20), StringAlignment.Far);
            y += 20;
        }
    }

    private void DrawDetail(Graphics g, RectangleF d)
    {
        Theme.Card(g, d, radius: 14);
        float x = d.X + DetailPad, w = d.Width - 2 * DetailPad;
        if (Selected is null)
        {
            Theme.Paragraph(g, L.T("Выберите заявку в таблице - здесь появятся её данные и кнопки.",
                "Кестеден өтінімді таңдаңыз - мұнда оның деректері мен батырмалары шығады."), Theme.Body(14), Theme.Muted,
                new RectangleF(x, d.Y + 20, w, 80));
            return;
        }
        Participant p = Selected;
        Theme.Caption(g, L.T($"Заявка № {p.Id:00}", $"Өтінім № {p.Id:00}"), new RectangleF(x, d.Y + 12, w, 18));
        Theme.Avatar(g, x, d.Y + 36, 46, p.FullName, Theme.RoleColor(p.Role));
        Theme.Text(g, p.FullName, Theme.Bold(17), Theme.Ink, new RectangleF(x + 58, d.Y + 37, w - 58, 26),
            strike: p.Status == RegistrationStatus.Cancelled);
        Theme.Text(g, p.Email, Theme.Body(12), Theme.Muted, new RectangleF(x + 58, d.Y + 62, w - 58, 18));

        float y = d.Y + 94;
        Row(g, x, ref y, w, L.T("Заведение", "Оқу орны"), p.Institution.Length > 0 ? p.Institution : L.T("не указано", "көрсетілмеген"),
            p.Institution.Length == 0);
        RowPill(g, x, ref y, w, L.T("Роль", "Рөлі"), L.Role(p.Role), Theme.RoleColor(p.Role));
        Row(g, x, ref y, w, L.T("Уровень", "Деңгейі"), L.LevelLong(p.Level), false);
        RowPill(g, x, ref y, w, L.T("Статус", "Мәртебесі"), L.Status(p.Status), Theme.StatusColor(p.Status));
        Row(g, x, ref y, w, L.T("Команда", "Команда"), TeamText, TeamMuted);

        // Под строками: кнопка «Подтвердить» (для ждущих и отменённых) или зелёная пометка.
        float hy = d.Y + ConfirmY + ConfirmButton.Height / K + 6;
        if (p.Status == RegistrationStatus.Confirmed)
        {
            var box = new RectangleF(x, d.Y + ConfirmY, w, 52);
            Theme.Round(g, box, 10, Theme.Tint(Theme.Green));
            Theme.Paragraph(g, L.T("✓ Заявка подтверждена - участник попадёт в команду.",
                "✓ Өтінім расталды - қатысушы командаға кіреді."), Theme.Semi(13), Theme.GreenDark,
                new RectangleF(box.X + 12, box.Y + 8, box.Width - 24, box.Height - 10));
        }
        else
        {
            string hint = p.Status == RegistrationStatus.Pending
                ? L.T("Пока заявка ждёт, участник не попадёт в команду.", "Өтінім күтуде тұрғанда қатысушы командаға кірмейді.")
                : L.T("Заявка отменена. Подтвердите, если участник вернулся.", "Өтінімнен бас тартылды. Қатысушы қайтса, растаңыз.");
            Theme.Paragraph(g, hint, Theme.Body(12), Theme.Muted, new RectangleF(x, hy, w, 34));
        }
    }

    private static void Row(Graphics g, float x, ref float y, float w, string label, string value, bool muted)
    {
        Theme.Fill(g, new RectangleF(x, y, w, 1), Theme.Line);
        Theme.Text(g, label, Theme.Body(13), Theme.Muted, new RectangleF(x, y + 1, 110, RowH));
        Theme.Text(g, value, muted ? Theme.Italic(13) : Theme.Body(13), muted ? Theme.Faint : Theme.Ink,
            new RectangleF(x + 100, y + 1, w - 100, RowH), StringAlignment.Far);
        y += RowH;
    }

    private static void RowPill(Graphics g, float x, ref float y, float w, string label, string value, Color color)
    {
        Theme.Fill(g, new RectangleF(x, y, w, 1), Theme.Line);
        Theme.Text(g, label, Theme.Body(13), Theme.Muted, new RectangleF(x, y + 1, 110, RowH));
        float pw = Theme.PillWidth(value);
        Theme.Pill(g, x + w - pw, y + (RowH - 22) / 2 + 0.5f, value, color);
        y += RowH;
    }
}

/// <summary>Шаги работы на вкладке «Команды»: выполненные - зелёные, текущий - фиолетовый.</summary>
internal sealed class StepsLine : PaintedControl
{
    public StepsLine()
    {
        Height = S(28);
    }

    public List<string> Steps { get; } = [];

    /// <summary>Сколько первых шагов уже выполнено.</summary>
    public int Done { get; set; }

    protected override void Draw(Graphics g)
    {
        float x = 0;
        Font font = Theme.Semi(13);
        for (int i = 0; i < Steps.Count; i++)
        {
            bool done = i < Done, current = i == Done;
            var c = new RectangleF(x, (H - 24) / 2, 24, 24);
            if (done)
                Theme.Badge(g, c, "✓", Theme.Green, Color.White, 12);
            else if (current)
                Theme.Badge(g, c, (i + 1).ToString(), Theme.Violet, Color.White, 12);
            else
                Theme.Badge(g, c, (i + 1).ToString(), Theme.Selected, Theme.VioletDark, 12);
            float tw = Theme.Measure(Steps[i], font);
            Theme.Text(g, Steps[i], font, current ? Theme.Ink : done ? Theme.Text2 : Theme.Muted, new RectangleF(x + 32, 0, tw + 4, H));
            x += 32 + tw + 12;
            if (i < Steps.Count - 1)
            {
                Theme.Text(g, "→", Theme.Body(14), Theme.Faint, new RectangleF(x, 0, 20, H));
                x += 28;
            }
        }
    }
}

/// <summary>Вкладка «Команды»: карточки команд и сравнение их силы.</summary>
internal sealed class TeamBoard : PaintedControl
{
    private const int Columns = 5;
    private const float Gap = 14f;
    private const float HeaderH = 58f;
    private const float RowH = 46f;
    private const float FooterH = 38f;
    private const float BarH = 22f;

    private List<Team> teams = [];

    /// <summary>Размер команды из настроек - для подписи «3 из 4».</summary>
    public int TeamSize { get; set; } = TeamBuilder.DefaultTeamSize;

    public TeamBoard()
    {
        BackColor = Theme.Back;
    }

    /// <summary>Текст на месте карточек, когда команд нет.</summary>
    public string EmptyText { get; set; } = "";
    public string EmptyTitle { get; set; } = "";

    public IReadOnlyList<Team> Teams => teams;

    public void SetTeams(List<Team> value)
    {
        teams = value;
        UpdateHeight();
        Invalidate();
    }

    private int RowsInCard => Math.Max(3, teams.Count == 0 ? 0 : teams.Max(t => t.Members.Count + t.Reserved));

    private float CardHeight => HeaderH + 8 + RowsInCard * RowH + 8 + FooterH;

    private int CardRows => (teams.Count + Columns - 1) / Columns;

    private float StripHeight => 44 + teams.Count * BarH + 10;

    /// <summary>Высота по содержимому (для прокрутки, если команд больше пяти).</summary>
    public void UpdateHeight()
    {
        float h = teams.Count == 0 ? 240 : 6 + CardRows * (CardHeight + Gap) + StripHeight + 14;
        Height = Math.Max(S(h), Parent?.ClientSize.Height ?? 0);
    }

    protected override void Draw(Graphics g)
    {
        Theme.Fill(g, new RectangleF(0, 0, W, H), Theme.Back);
        if (teams.Count == 0)
        {
            var box = new RectangleF(W / 2 - 300, 30, 600, 150);
            Theme.Card(g, box);
            Theme.Badge(g, new RectangleF(box.X + box.Width / 2 - 22, box.Y + 18, 44, 44), "⚡", Theme.Selected, Theme.Violet, 20);
            Theme.Text(g, EmptyTitle, Theme.Bold(17), Theme.Ink, new RectangleF(box.X, box.Y + 70, box.Width, 26), StringAlignment.Center);
            using var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center };
            using var brush = new SolidBrush(Theme.Text2);
            g.DrawString(EmptyText, Theme.Body(13), brush, new RectangleF(box.X + 30, box.Y + 100, box.Width - 60, 44), format);
            return;
        }

        float cw = (W - 12 - (Columns - 1) * Gap) / Columns;
        for (int i = 0; i < teams.Count; i++)
        {
            float x = 6 + (i % Columns) * (cw + Gap);
            float y = 6 + (i / Columns) * (CardHeight + Gap);
            DrawCard(g, teams[i], new RectangleF(x, y, cw, CardHeight));
        }

        float sy = 6 + CardRows * (CardHeight + Gap);
        var strip = new RectangleF(6, sy, W - 12, StripHeight - 6);
        Theme.Card(g, strip);
        Theme.Caption(g, L.T("Сила команды = сумма уровней (новичок 1, средний 2, опытный 3). Чем ровнее полосы, тем честнее разделение",
                "Команда күші = деңгейлер қосындысы (бастауыш 1, орта 2, тәжірибелі 3). Жолақтар неғұрлым тең болса, соғұрлым әділ"),
            new RectangleF(strip.X + 18, strip.Y + 12, strip.Width - 36, 18));
        int maxTotal = Math.Max(1, teams.Max(t => t.TotalLevel));
        float y0 = strip.Y + 36;
        foreach (Team t in teams)
        {
            Theme.Text(g, L.TeamTitle(t), Theme.Body(13), Theme.Text2, new RectangleF(strip.X + 18, y0, 130, BarH));
            var track = new RectangleF(strip.X + 150, y0 + 6, strip.Width - 150 - 54, 10);
            Theme.Round(g, track, 5, Theme.Soft);
            Color c = Theme.TeamColor(t.Number);
            Theme.RoundGradient(g, new RectangleF(track.X, track.Y, track.Width * t.TotalLevel / maxTotal, track.Height), 5, c, Theme.Wash(c, 0.35f));
            Theme.Text(g, t.TotalLevel.ToString(), Theme.Number(15), Theme.Ink, new RectangleF(track.Right + 12, y0, 30, BarH));
            y0 += BarH;
        }
    }

    private void DrawCard(Graphics g, Team team, RectangleF r)
    {
        Theme.Card(g, r);
        Color c = Theme.TeamColor(team.Number);
        var head = new RectangleF(r.X, r.Y, r.Width, HeaderH);
        using (GraphicsPath path = TopRounded(head, Theme.Radius))
        using (var brush = new LinearGradientBrush(new RectangleF(head.X - 1, head.Y - 1, head.Width + 2, head.Height + 2), c,
                   Theme.Wash(c, 0.2f), 45f))
            g.FillPath(brush, path);
        string label = team.IsOwn
            ? L.T($"СВОЯ КОМАНДА · {team.Members.Count + team.Reserved} ИЗ {TeamSize}", $"ӨЗ КОМАНДАСЫ · {TeamSize}-ТЕН {team.Members.Count + team.Reserved}")
            : L.T("СОБРАЛА ПРОГРАММА", "БАҒДАРЛАМА ҚҰРДЫ");
        Theme.Text(g, label, Theme.Semi(10), Color.FromArgb(220, Color.White), new RectangleF(head.X + 14, head.Y + 9, head.Width - 80, 14));
        if (team.IsOwn)
            Theme.Text(g, team.Name!, Theme.Bold(18), Color.White, new RectangleF(head.X + 14, head.Y + 25, head.Width - 84, 26));
        else
            Theme.Text(g, L.TeamNameShort(team.Number), Theme.Bold(18), Color.White, new RectangleF(head.X + 14, head.Y + 25, head.Width - 84, 26));
        var power = new RectangleF(head.Right - 56, head.Y + 9, 44, 40);
        Theme.Round(g, power, 10, Color.FromArgb(50, Color.White));
        Theme.Text(g, L.T("сила", "күші"), Theme.Body(10), Color.White, new RectangleF(power.X, power.Y + 3, power.Width, 13), StringAlignment.Center);
        Theme.Text(g, team.TotalLevel.ToString(), Theme.Number(19), Color.White, new RectangleF(power.X, power.Y + 15, power.Width, 24),
            StringAlignment.Center);

        float y = head.Bottom + 8;
        foreach (Participant m in team.Members)
        {
            Color rc = Theme.RoleColor(m.Role);
            Theme.Avatar(g, r.X + 12, y + 8, 30, m.FullName, rc);
            float lw = Theme.LevelWidth(8, 3);
            float tx = r.X + 50, tw = r.Right - 12 - lw - 8 - tx;
            Theme.Text(g, (m.Id == team.CaptainId ? "★ " : "") + m.FullName, Theme.Semi(13), Theme.Ink, new RectangleF(tx, y + 6, tw, 18));
            string role = L.Role(m.Role) + (m.Id == team.CaptainId ? L.T(" · капитан", " · капитан")
                : team.AddedIds.Contains(m.Id) ? L.T(" · добавлен", " · қосылды") : "");
            Theme.Text(g, role, Theme.Semi(11), team.AddedIds.Contains(m.Id) ? Theme.Violet : Theme.Darker(rc), new RectangleF(tx, y + 24, tw, 15));
            Theme.Level(g, r.Right - 12 - lw, y + 19, m.Level, 8, 3);
            Theme.Fill(g, new RectangleF(r.X + 12, y + RowH - 1, r.Width - 24, 1), Theme.Line);
            y += RowH;
        }
        for (int i = 0; i < team.Reserved; i++)
        {
            using (var pen = new Pen(Theme.Faint, 1.2f) { DashStyle = DashStyle.Dash })
                g.DrawEllipse(pen, r.X + 12, y + 8, 30, 30);
            Theme.Text(g, L.T("ждёт ответа капитана", "капитан жауабын күтуде"), Theme.Italic(12), Theme.Orange,
                new RectangleF(r.X + 50, y + 6, r.Width - 60, 18));
            Theme.Text(g, L.Role(team.ReservedRoles[i]), Theme.Semi(11), Theme.Darker(Theme.RoleColor(team.ReservedRoles[i])),
                new RectangleF(r.X + 50, y + 24, r.Width - 60, 15));
            y += RowH;
        }

        float fy = r.Bottom - FooterH;
        Theme.Fill(g, new RectangleF(r.X, fy, r.Width, 1), Theme.Line);
        List<Role> missing = team.StillMissing();
        float x = r.X + 12;
        foreach (Role role in Enum.GetValues<Role>())
        {
            Theme.Round(g, new RectangleF(x, fy + (FooterH - 11) / 2, 11, 11), 3, missing.Contains(role) ? Theme.Empty : Theme.RoleColor(role));
            x += 15;
        }
        string text = missing.Count == 0
            ? L.T("Все роли на месте", "Барлық рөл бар")
            : L.T("Нет: ", "Жоқ: ") + string.Join(", ", missing.Select(m => L.Role(m).ToLowerInvariant()));
        Theme.Text(g, text, Theme.Semi(12), missing.Count == 0 ? Theme.GreenDark : Theme.Red,
            new RectangleF(x + 4, fy, r.Right - 10 - x - 4, FooterH));
    }

    private static GraphicsPath TopRounded(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
        path.CloseFigure();
        return path;
    }
}

/// <summary>Сообщение на вкладке «Команды»: светлая цветная плашка с текстом.</summary>
internal sealed class NoteBox : PaintedControl
{
    public NoteBox()
    {
        Height = S(38);
    }

    public Color Accent { get; set; } = Theme.Green;

    public void FitWidth() => Width = S(Theme.Measure(Text, Theme.Semi(13)) + 30);

    protected override void Draw(Graphics g)
    {
        var r = new RectangleF(0.5f, 0.5f, W - 1, H - 1);
        Theme.Round(g, r, 12, Theme.Tint(Accent));
        Theme.Text(g, Text, Theme.Semi(13), Theme.Darker(Theme.Darker(Accent)), new RectangleF(r.X + 14, r.Y, r.Width - 20, r.Height));
    }
}
