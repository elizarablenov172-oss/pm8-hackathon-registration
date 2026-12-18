using System.Drawing.Drawing2D;
using Hackathon.App.Ui;
using Hackathon.Core;

namespace Hackathon.App;

/// <summary>Общее для небольших окон: белый заголовок Windows, шапка с переходом цвета, светлый подвал.</summary>
internal abstract class SoftDialog : Form
{
    protected const float Pad = 28f;
    protected const float HeadH = 78f;
    protected const float FootH = 66f;

    protected SoftDialog(float width, float height)
    {
        Text = L.T("Регистрация на хакатон", "Хакатонға тіркеу");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        DoubleBuffered = true;
        Icon = Theme.AppIcon();
        KeyPreview = true;
        LogicalW = width;
        LogicalH = height;
        ClientSize = new Size(S(width), S(height));
    }

    protected float LogicalW { get; }
    protected float LogicalH { get; }

    protected abstract string Heading { get; }
    protected abstract string SubHeading { get; }

    protected int S(float logical) => Theme.S(this, logical);

    /// <summary>Кнопки подвала справа налево; первая в списке - крайняя правая.</summary>
    protected void AddFooterButtons(params SoftButton[] buttons)
    {
        int x = ClientSize.Width - S(Pad - 2);
        foreach (SoftButton b in buttons)
        {
            b.PadX = 20;
            b.FitWidth();
            x -= b.Width;
            b.Location = new Point(x, ClientSize.Height - S(FootH) + (S(FootH) - b.Height) / 2);
            x -= S(10);
            Controls.Add(b);
        }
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
        float w = LogicalW;
        using (var brush = new LinearGradientBrush(new RectangleF(-1, 0, w + 2, HeadH), Theme.VioletDark, Theme.Rose, 0f))
        {
            brush.InterpolationColors = new ColorBlend { Colors = [Theme.VioletDark, Theme.Purple, Theme.Rose], Positions = [0f, 0.5f, 1f] };
            g.FillRectangle(brush, new RectangleF(0, 0, w, HeadH));
        }
        Theme.Text(g, Heading, Theme.Bold(22), Color.White, new RectangleF(Pad, 12, w - 2 * Pad, 34));
        Theme.Text(g, SubHeading, Theme.Body(13), Color.FromArgb(225, Color.White), new RectangleF(Pad, 46, w - 2 * Pad, 20));
        Theme.Fill(g, new RectangleF(0, LogicalH - FootH, w, FootH), Theme.Back);
        Theme.Fill(g, new RectangleF(0, LogicalH - FootH, w, 1), Theme.Frame);
        DrawBody(g);
    }

    protected virtual void DrawBody(Graphics g)
    {
    }
}

/// <summary>
/// Окно «Запросы»: запросы на вступление (капитан принимает или отклоняет) и список своих команд
/// с кодами-приглашениями и контактами капитанов.
/// </summary>
internal sealed class RequestsForm : SoftDialog
{
    private readonly Registry registry;
    private readonly Action<string> changed;
    private readonly Panel scroll = new() { AutoScroll = true, BackColor = Theme.Back };
    private readonly RequestsBoard board;

    /// <param name="changed">Вызывается после ответа на запрос; текст - для строки подвала главного окна.</param>
    public RequestsForm(Registry registry, Action<string> changed) : base(920f, 680f)
    {
        this.registry = registry;
        this.changed = changed;
        board = new RequestsBoard(registry, Answer);
        scroll.Bounds = new Rectangle(0, S(HeadH), ClientSize.Width, ClientSize.Height - S(HeadH) - S(FootH));
        scroll.Controls.Add(board);
        scroll.Resize += (_, _) => FitBoard();
        Controls.Add(scroll);
        var close = new SoftButton { Text = L.T("Закрыть", "Жабу"), Kind = ButtonKind.Outline, DialogResult = DialogResult.OK };
        AddFooterButtons(close);
        CancelButton = close;
        AcceptButton = close;
        board.Rebuild();
        FitBoard();
    }

    protected override string Heading => L.T("Запросы и свои команды", "Сұраныстар және өз командалары");

    protected override string SubHeading => L.T("Капитан принимает или отклоняет запрос. Принятый участник сразу входит в команду.",
        "Капитан сұранысты қабылдайды не қабылдамайды. Қабылданған қатысушы бірден командаға кіреді.");

    /// <summary>Ответ на запрос так же, как кнопкой (для утилиты снимков).</summary>
    internal void Answer(int requestId, bool accept)
    {
        JoinRequest? request = registry.PendingRequests().FirstOrDefault(r => r.Id == requestId);
        if (request is null)
            return;
        string name = registry.Find(request.ParticipantId)?.FullName ?? "";
        string team = registry.FindTeam(request.TeamId)?.Name ?? "";
        try
        {
            if (accept)
            {
                registry.AcceptRequest(requestId);
                changed(L.T($"✓ {name} принят(а) в команду «{team}»", $"✓ {name} «{team}» командасына қабылданды"));
            }
            else
            {
                registry.DeclineRequest(requestId);
                changed(L.T($"✓ запрос отклонён: {name} - без команды", $"✓ сұраныс қабылданбады: {name} - командасыз"));
            }
        }
        catch (RegistryException ex)
        {
            using var box = new MessageForm(L.T("Запрос не принят", "Сұраныс қабылданбады"),
                string.Join("\n", ex.TeamErrors.Select(L.TeamError)), Theme.Red, 520f, ("OK", DialogResult.OK, ButtonKind.Outline));
            box.ShowDialog(this);
        }
        board.Rebuild();
        FitBoard();
    }

    private void FitBoard()
    {
        board.Width = scroll.ClientSize.Width;
        board.UpdateHeight();
    }
}

/// <summary>Содержимое окна «Запросы»: строки запросов с кнопками и строки своих команд.</summary>
internal sealed class RequestsBoard : PaintedControl
{
    private const float Side = 28f;
    private const float RequestH = 84f;
    private const float TeamH = 64f;
    private const float CaptionH = 40f;

    private readonly Registry registry;
    private readonly Action<int, bool> answer;
    private readonly List<SoftButton> buttons = [];
    private List<JoinRequest> requests = [];
    private List<TeamRecord> teams = [];

    public RequestsBoard(Registry registry, Action<int, bool> answer)
    {
        this.registry = registry;
        this.answer = answer;
        BackColor = Theme.Back;
    }

    private float TeamsTop => 14 + CaptionH + Math.Max(1, requests.Count) * (RequestH + 10) + 16;

    public void Rebuild()
    {
        requests = registry.PendingRequests();
        teams = registry.Teams();
        foreach (SoftButton b in buttons)
        {
            Controls.Remove(b);
            b.Dispose();
        }
        buttons.Clear();
        foreach (JoinRequest r in requests)
        {
            var accept = new SoftButton { Text = L.T("✓ Принять", "✓ Қабылдау"), Kind = ButtonKind.Success, FontPx = 13, PadX = 14 };
            var decline = new SoftButton { Text = L.T("Отклонить", "Бас тарту"), Kind = ButtonKind.Danger, FontPx = 13, PadX = 14 };
            accept.Enabled = !registry.IsFull(r.TeamId);
            int id = r.Id;
            accept.Click += (_, _) => answer(id, true);
            decline.Click += (_, _) => answer(id, false);
            accept.FitWidth();
            decline.FitWidth();
            buttons.Add(accept);
            buttons.Add(decline);
            Controls.Add(accept);
            Controls.Add(decline);
        }
        PerformLayout();
        Invalidate();
    }

    public void UpdateHeight()
    {
        float h = TeamsTop + CaptionH + Math.Max(1, teams.Count) * (TeamH + 8) + 16;
        Height = Math.Max(S(h), Parent?.ClientSize.Height ?? 0);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        for (int i = 0; i < requests.Count && 2 * i + 1 < buttons.Count; i++)
        {
            float y = 14 + CaptionH + i * (RequestH + 10);
            SoftButton accept = buttons[2 * i], decline = buttons[2 * i + 1];
            accept.Height = decline.Height = S(36);
            int top = S(y + (RequestH - 36) / 2);
            decline.Location = new Point(S(W - Side - 16) - decline.Width, top);
            accept.Location = new Point(decline.Left - S(8) - accept.Width, top);
        }
    }

    protected override void Draw(Graphics g)
    {
        Theme.Fill(g, new RectangleF(0, 0, W, H), Theme.Back);
        float x = Side, w = W - 2 * Side;
        Theme.Caption(g, L.T($"ЗАПРОСЫ НА ВСТУПЛЕНИЕ · {requests.Count}", $"КІРУ СҰРАНЫСТАРЫ · {requests.Count}"),
            new RectangleF(x, 22, w, 18));
        float y = 14 + CaptionH;
        if (requests.Count == 0)
        {
            var empty = new RectangleF(x, y, w, RequestH);
            Theme.Card(g, empty, radius: 14);
            Theme.Text(g, L.T("Новых запросов нет. Участники отправляют их в окне заявки: «Команда» → «Запрос капитану».",
                    "Жаңа сұраныс жоқ. Қатысушылар оны өтінім терезесінде жібереді: «Команда» → «Капитанға сұраныс»."),
                Theme.Body(13), Theme.Muted, new RectangleF(empty.X + 20, empty.Y, empty.Width - 40, empty.Height));
        }
        foreach (JoinRequest r in requests)
        {
            DrawRequest(g, r, new RectangleF(x, y, w, RequestH));
            y += RequestH + 10;
        }

        float ty = TeamsTop;
        Theme.Caption(g, L.T($"СВОИ КОМАНДЫ · {teams.Count} · В КОМАНДЕ ДО {registry.TeamSize} ЧЕЛОВЕК",
            $"ӨЗ КОМАНДАЛАРЫ · {teams.Count} · КОМАНДАДА {registry.TeamSize} АДАМҒА ДЕЙІН"), new RectangleF(x, ty + 8, w, 18));
        ty += CaptionH;
        if (teams.Count == 0)
        {
            var empty = new RectangleF(x, ty, w, TeamH);
            Theme.Card(g, empty, radius: 14);
            Theme.Text(g, L.T("Своих команд пока нет. Команду создают в окне заявки: «Команда» → «Создать свою».",
                    "Өз командалары әзірге жоқ. Команданы өтінім терезесінде құрады: «Команда» → «Өз командасын құру»."),
                Theme.Body(13), Theme.Muted, new RectangleF(empty.X + 20, empty.Y, empty.Width - 40, empty.Height));
        }
        for (int i = 0; i < teams.Count; i++)
        {
            DrawTeam(g, teams[i], i + 1, new RectangleF(x, ty, w, TeamH));
            ty += TeamH + 8;
        }
    }

    private void DrawRequest(Graphics g, JoinRequest r, RectangleF box)
    {
        Theme.Card(g, box, radius: 14);
        Participant? p = registry.Find(r.ParticipantId);
        TeamRecord? team = registry.FindTeam(r.TeamId);
        if (p is null || team is null)
            return;
        Theme.Avatar(g, box.X + 16, box.Y + (box.Height - 40) / 2, 40, p.FullName, Theme.RoleColor(p.Role));
        float tx = box.X + 68;
        Theme.Text(g, p.FullName, Theme.Semi(15), Theme.Ink, new RectangleF(tx, box.Y + 8, 300, 22));
        float pw = Theme.Pill(g, tx, box.Y + 32, L.Role(p.Role), Theme.RoleColor(p.Role));
        Theme.Level(g, tx + pw + 10, box.Y + 39, p.Level);
        if (p.Status != RegistrationStatus.Confirmed)
            Theme.Text(g, L.T("заявка не подтверждена", "өтінім расталмаған"), Theme.Italic(11), Theme.Orange,
                new RectangleF(tx + pw + 60, box.Y + 33, 200, 18));
        string contact = p.Email + (p.Institution.Length > 0 ? " · " + p.Institution : "");
        Theme.Text(g, contact, Theme.Body(11), Theme.Muted, new RectangleF(tx, box.Y + 58, 300, 18));

        float mx = box.X + 400;
        Theme.Text(g, "→", Theme.Bold(18), Theme.Faint, new RectangleF(mx, box.Y, 24, box.Height));
        Theme.Text(g, "«" + team.Name + "»", Theme.Bold(14), Theme.VioletDark, new RectangleF(mx + 28, box.Y + 14, 200, 20));
        string captain = registry.Find(team.CaptainId)?.FullName ?? "";
        string places = registry.IsFull(team.Id) ? L.T("мест нет", "орын жоқ") : L.Places(registry.Occupied(team.Id), registry.TeamSize);
        Theme.Text(g, L.T($"{places} · капитан {captain}", $"{places} · капитан {captain}"), Theme.Body(12),
            registry.IsFull(team.Id) ? Theme.Red : Theme.Text2, new RectangleF(mx + 28, box.Y + 38, 230, 18));
    }

    private void DrawTeam(Graphics g, TeamRecord team, int number, RectangleF box)
    {
        Theme.Card(g, box, radius: 14);
        Color c = Theme.TeamColor(number);
        Theme.Round(g, new RectangleF(box.X + 16, box.Y + (box.Height - 34) / 2, 34, 34), 10, c);
        Theme.Text(g, team.Name.Length > 0 ? team.Name[..1].ToUpperInvariant() : "?", Theme.Bold(16), Color.White,
            new RectangleF(box.X + 16, box.Y + (box.Height - 34) / 2, 34, 34), StringAlignment.Center);
        float tx = box.X + 64;
        Theme.Text(g, team.Name, Theme.Semi(15), Theme.Ink, new RectangleF(tx, box.Y + 10, 200, 22));
        Theme.Text(g, L.Places(registry.Occupied(team.Id), registry.TeamSize) + " · " + MissingText(team),
            Theme.Body(12), Theme.Text2, new RectangleF(tx, box.Y + 34, 220, 18));

        // Код-приглашение - крупно, моноширинным шрифтом.
        float cx = box.X + 300;
        Theme.Caption(g, L.T("КОД", "КОД"), new RectangleF(cx, box.Y + 10, 60, 16));
        var code = new RectangleF(cx, box.Y + 28, 112, 26);
        Theme.Round(g, code, 8, Theme.Selected);
        Theme.Text(g, InviteCode.Format(team.Code), Theme.Number(15), Theme.VioletDark, code, StringAlignment.Center);

        Participant? captain = registry.Find(team.CaptainId);
        float kx = box.X + 440;
        Theme.Caption(g, L.T("КАПИТАН", "КАПИТАН"), new RectangleF(kx, box.Y + 10, 120, 16));
        Theme.Text(g, captain?.FullName ?? "", Theme.Semi(13), Theme.Ink, new RectangleF(kx, box.Y + 26, box.Right - kx - 16, 20));
        Theme.Text(g, captain?.Email ?? "", Theme.Body(12), Theme.Muted, new RectangleF(kx, box.Y + 44, box.Right - kx - 16, 18));
    }

    private string MissingText(TeamRecord team)
    {
        List<Participant> members = registry.MembersOf(team.Id).Where(m => m.Status != RegistrationStatus.Cancelled).ToList();
        List<Role> missing = Enum.GetValues<Role>().Where(r => members.All(m => m.Role != r)).ToList();
        return missing.Count == 0 ? L.T("все роли есть", "барлық рөл бар")
            : L.T("нет: ", "жоқ: ") + string.Join(", ", missing.Select(r => L.Role(r).ToLowerInvariant()));
    }
}

/// <summary>Окно «Настройки хакатона»: сколько человек может быть в команде.</summary>
internal sealed class SettingsForm : SoftDialog
{
    private readonly Stepper sizeStepper = new() { Minimum = TeamBuilder.MinTeamSize, Maximum = TeamBuilder.MaxTeamSize };
    private readonly int smallest;

    /// <param name="size">Текущий размер команды.</param>
    /// <param name="smallest">Меньше нельзя: столько людей уже в самой большой своей команде.</param>
    public SettingsForm(int size, int smallest) : base(600f, 340f)
    {
        this.smallest = smallest;
        sizeStepper.Value = size;
        sizeStepper.Location = new Point(S(Pad), S(HeadH + 54));
        sizeStepper.ValueChanged += (_, _) => Invalidate();
        Controls.Add(sizeStepper);
        var save = new SoftButton { Text = L.T("✓  Сохранить", "✓  Сақтау"), Kind = ButtonKind.Success };
        var cancel = new SoftButton { Text = L.T("Отмена", "Бас тарту"), Kind = ButtonKind.Outline, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => { if (sizeStepper.Value >= this.smallest) DialogResult = DialogResult.OK; };
        AddFooterButtons(save, cancel);
        AcceptButton = save;
        CancelButton = cancel;
    }

    public int TeamSize => sizeStepper.Value;

    internal void SetValue(int value) => sizeStepper.Value = value;

    protected override string Heading => L.T("Настройки хакатона", "Хакатон баптаулары");

    protected override string SubHeading => L.T("Сохраняются в файле заявок вместе с участниками и командами.",
        "Өтінімдер файлында қатысушылармен және командалармен бірге сақталады.");

    protected override void DrawBody(Graphics g)
    {
        Theme.Caption(g, L.T("СКОЛЬКО ЧЕЛОВЕК В КОМАНДЕ, НЕ БОЛЬШЕ", "КОМАНДАДА НЕШЕ АДАМ, КӨП ЕМЕС"), new RectangleF(Pad, HeadH + 26, 400, 18));
        float tx = Pad + 140;
        Theme.Paragraph(g, L.T("Действует и для своих команд участников (в полную команду вступить нельзя), " +
                               "и для команд, которые собирает программа.",
                "Қатысушылардың өз командаларына да (толық командаға кіруге болмайды), " +
                "бағдарлама құратын командаларға да қолданылады."), Theme.Body(13), Theme.Text2,
            new RectangleF(tx, HeadH + 50, LogicalW - Pad - tx, 60));
        string note = sizeStepper.Value < smallest
            ? L.T($"Меньше {smallest} нельзя: в одной из своих команд уже {smallest} человек.",
                $"{smallest}-ден аз болмайды: өз командалардың бірінде {smallest} адам бар.")
            : L.T($"Своих команд и участников это не меняет; распределение без команды нужно запустить ещё раз.",
                "Өз командалары мен қатысушылар өзгермейді; командасыздарды бөлуді қайта іске қосу керек.");
        Theme.Paragraph(g, note, Theme.Body(12), sizeStepper.Value < smallest ? Theme.Red : Theme.Muted,
            new RectangleF(Pad, HeadH + 130, LogicalW - 2 * Pad, 40));
    }
}

/// <summary>Окно с готовым текстом (контакты для капитанов) и кнопкой «Скопировать».</summary>
internal sealed class TextReportForm : SoftDialog
{
    private readonly string heading;
    private readonly string sub;
    private readonly TextBox box = new();

    public TextReportForm(string heading, string sub, string text) : base(820f, 620f)
    {
        this.heading = heading;
        this.sub = sub;
        box.Multiline = true;
        box.ReadOnly = true;
        box.ScrollBars = ScrollBars.Vertical;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Theme.Soft;
        box.Font = new Font("Consolas", 10.5f);
        box.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
        box.Bounds = new Rectangle(S(Pad), S(HeadH + 18), ClientSize.Width - 2 * S(Pad), ClientSize.Height - S(HeadH + 18) - S(FootH) - S(14));
        Controls.Add(box);
        var copy = new SoftButton { Text = L.T("Скопировать", "Көшіру"), Kind = ButtonKind.Primary };
        var close = new SoftButton { Text = L.T("Закрыть", "Жабу"), Kind = ButtonKind.Outline, DialogResult = DialogResult.OK };
        copy.Click += (_, _) =>
        {
            Clipboard.SetText(box.Text);
            int right = copy.Right;
            copy.Text = L.T("✓ Скопировано", "✓ Көшірілді");
            copy.FitWidth();
            copy.Left = right - copy.Width;
        };
        AddFooterButtons(close, copy);
        CancelButton = close;
        Shown += (_, _) => { box.SelectionStart = 0; box.SelectionLength = 0; close.Focus(); };
    }

    protected override string Heading => heading;

    protected override string SubHeading => sub;
}
