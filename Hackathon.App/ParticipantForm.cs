using System.Drawing.Drawing2D;
using Hackathon.App.Ui;
using Hackathon.Core;

namespace Hackathon.App;

/// <summary>
/// Окно добавления и изменения заявки. Проверка идёт при каждом изменении поля:
/// ошибки видны сразу, а кнопка «Сохранить» нажимается, только когда ошибок нет.
/// Блок «Команда»: без команды, создать свою, вступить по коду или отправить запрос капитану.
/// </summary>
internal sealed class ParticipantForm : Form
{
    private const float FormW = 880f;
    private const float FormH = 806f;
    private const float HeadH = 78f;
    private const float FootH = 66f;
    private const float Margin0 = 28f;
    private const float LeftW = 400f;
    private const float RightX = 468f;
    private const float TeamY = 438f;
    private const float TeamDetailY = TeamY + 76f;
    private const float ResultY = 628f;
    private const float ResultH = 92f;

    private readonly Participant source;
    private readonly Registry registry;
    private readonly IReadOnlyList<Participant> others;
    private readonly bool isNew;
    private readonly int shownId;

    private readonly TextBox nameBox = new();
    private readonly TextBox emailBox = new();
    private readonly TextBox institutionBox = new();
    private readonly DateTimePicker datePicker = new();
    private readonly FieldFrame nameFrame, emailFrame, institutionFrame;
    private readonly Dictionary<Role, Chip> roleChips = [];
    private readonly Dictionary<int, Chip> levelChips = [];
    private readonly Dictionary<RegistrationStatus, Chip> statusChips = [];
    private readonly SoftButton saveButton = new() { Kind = ButtonKind.Success, FontPx = 15, PadX = 26 };
    private readonly SoftButton cancelButton = new() { Kind = ButtonKind.Outline, DialogResult = DialogResult.Cancel, PadX = 20 };
    private readonly HashSet<Control> touched = [];
    private readonly List<(string Text, float X, float Y, float W)> hints = [];

    // Блок «Команда»
    private readonly Dictionary<TeamChoiceKind, Chip> teamChips = [];
    private readonly TextBox teamNameBox = new();
    private readonly TextBox codeBox = new();
    private readonly FieldFrame teamNameFrame, codeFrame;
    private readonly ComboBox teamCombo = new();
    private readonly List<TeamRecord> requestable;
    private readonly Caption detailCaption = new();
    private TeamChoiceKind teamKind;

    private List<ValidationError> errors = [];
    private List<TeamError> teamErrors = [];

    /// <param name="participant">Заявка для изменения или заготовка новой (с датой регистрации).</param>
    /// <param name="registry">Реестр - для проверки повтора e-mail, кодов и списка команд (окно его не меняет).</param>
    public ParticipantForm(Participant participant, Registry registry, bool isNew)
    {
        source = participant.Clone();
        this.registry = registry;
        others = registry.All();
        IEnumerable<string> institutions = registry.Institutions();
        this.isNew = isNew;
        shownId = isNew ? registry.LastId + 1 : participant.Id;

        Text = isNew ? L.T("Новая заявка", "Жаңа өтінім") : L.T("Изменение заявки", "Өтінімді өзгерту");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        DoubleBuffered = true;
        Icon = Theme.AppIcon();
        ClientSize = new Size(S(FormW), S(FormH));

        // Левая колонка: поля ввода.
        float y = HeadH + 22;
        nameFrame = AddField(L.T("ФАМИЛИЯ И ИМЯ *", "ТЕГІ МЕН АТЫ *"), nameBox, ref y);
        emailFrame = AddField(L.T("E-MAIL * (ДЛЯ СВЯЗИ С УЧАСТНИКОМ)", "E-MAIL * (ҚАТЫСУШЫМЕН БАЙЛАНЫС)"), emailBox, ref y);
        institutionFrame = AddField(L.T("УЧЕБНОЕ ЗАВЕДЕНИЕ (МОЖНО НЕ ЗАПОЛНЯТЬ)", "ОҚУ ОРНЫ (ТОЛТЫРМАУҒА БОЛАДЫ)"), institutionBox, ref y);
        institutionBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        institutionBox.AutoCompleteSource = AutoCompleteSource.CustomSource;
        institutionBox.AutoCompleteCustomSource.AddRange(institutions.ToArray());

        AddCaption(L.T("ДАТА РЕГИСТРАЦИИ", "ТІРКЕЛГЕН КҮНІ"), Margin0, y);
        datePicker.Format = DateTimePickerFormat.Custom;
        datePicker.CustomFormat = "dd.MM.yyyy  HH:mm";
        datePicker.Font = Theme.InputFont;
        datePicker.Bounds = new Rectangle(S(Margin0), S(y + 22), S(200), datePicker.PreferredSize.Height);
        Controls.Add(datePicker);

        // Правая колонка: роль, уровень, статус - фишки с пояснениями.
        float ry = HeadH + 22;
        AddCaption(L.T("РОЛЬ В КОМАНДЕ", "КОМАНДАДАҒЫ РӨЛІ"), RightX, ry);
        float cx = RightX, cy = ry + 22;
        foreach (Role role in Enum.GetValues<Role>())
        {
            Chip chip = MakeChip(L.Role(role), Theme.RoleColor(role), Theme.RoleColor(role));
            if (cx + chip.Width / Theme.Scale(this) > FormW - Margin0)
            {
                cx = RightX;
                cy += 42;
            }
            chip.Location = new Point(S(cx), S(cy));
            cx += chip.Width / Theme.Scale(this) + 8;
            Role r = role;
            chip.Click += (_, _) => { source.Role = r; Revalidate(); };
            roleChips[role] = chip;
        }

        ry = cy + 34 + 22;
        AddCaption(L.T("УРОВЕНЬ ПОДГОТОВКИ", "ДАЙЫНДЫҚ ДЕҢГЕЙІ"), RightX, ry);
        cx = RightX;
        for (int level = Participant.MinLevel; level <= Participant.MaxLevel; level++)
        {
            Chip chip = MakeChip(L.LevelTitle(level), Color.Empty, Theme.Violet);
            chip.Level = level;
            chip.FitWidth();
            chip.Location = new Point(S(cx), S(ry + 22));
            cx += chip.Width / Theme.Scale(this) + 8;
            int l = level;
            chip.Click += (_, _) => { source.Level = l; Revalidate(); };
            levelChips[level] = chip;
        }
        hints.Add((L.T("Уровень нужен, чтобы силы команд получились равными.", "Деңгей командалар күшін теңестіру үшін керек."),
            RightX, ry + 22 + 38, FormW - Margin0 - RightX));

        ry += 22 + 38 + 34;
        AddCaption(L.T("СТАТУС ЗАЯВКИ", "ӨТІНІМ МӘРТЕБЕСІ"), RightX, ry);
        cx = RightX;
        foreach (RegistrationStatus status in new[] { RegistrationStatus.Pending, RegistrationStatus.Confirmed, RegistrationStatus.Cancelled })
        {
            Chip chip = MakeChip(L.Status(status), Theme.StatusColor(status), Theme.StatusColor(status));
            chip.Location = new Point(S(cx), S(ry + 22));
            cx += chip.Width / Theme.Scale(this) + 8;
            RegistrationStatus st = status;
            chip.Click += (_, _) => { source.Status = st; Revalidate(); };
            statusChips[status] = chip;
        }
        hints.Add((L.T("В команды попадают только подтверждённые заявки.", "Командаларға тек расталған өтінімдер кіреді."),
            RightX, ry + 22 + 38, FormW - Margin0 - RightX));

        // Блок «Команда» на всю ширину.
        AddCaption(L.T("КОМАНДА", "КОМАНДА"), Margin0, TeamY + 14);
        TeamRecord? current = isNew ? null : registry.FindTeam(source.TeamId ?? 0);
        TeamRecord? waiting = isNew ? null : registry.WaitingFor(source.Id);
        var kinds = new List<(TeamChoiceKind Kind, string Text)>();
        if (current is not null)
            kinds.Add((TeamChoiceKind.Keep, L.T($"Остаться в «{current.Name}»", $"«{current.Name}» құрамында қалу")));
        else if (waiting is not null)
            kinds.Add((TeamChoiceKind.Keep, L.T($"Ждать ответа «{waiting.Name}»", $"«{waiting.Name}» жауабын күту")));
        kinds.Add((TeamChoiceKind.None, L.T("Без команды", "Командасыз")));
        kinds.Add((TeamChoiceKind.Create, L.T("Создать свою", "Өз командасын құру")));
        kinds.Add((TeamChoiceKind.JoinByCode, L.T("Вступить по коду", "Код арқылы кіру")));
        kinds.Add((TeamChoiceKind.Request, L.T("Запрос капитану", "Капитанға сұраныс")));
        cx = Margin0 + Theme.Measure(L.T("КОМАНДА", "КОМАНДА"), Theme.Semi(11)) + 18;
        foreach ((TeamChoiceKind kind, string text) in kinds)
        {
            Chip chip = MakeChip(text, Color.Empty, Theme.Violet);
            chip.Location = new Point(S(cx), S(TeamY + 6));
            cx += chip.Width / Theme.Scale(this) + 8;
            TeamChoiceKind k = kind;
            chip.Click += (_, _) => SetTeamKind(k);
            teamChips[kind] = chip;
        }
        teamKind = kinds[0].Kind;

        detailCaption.Location = new Point(S(Margin0), S(TeamDetailY - 26));
        Controls.Add(detailCaption);
        teamNameFrame = new FieldFrame { Bounds = new Rectangle(S(Margin0), S(TeamDetailY), S(LeftW), S(40)) };
        teamNameFrame.Wrap(teamNameBox);
        teamNameBox.MaxLength = TeamRecord.MaxNameLength + 10;
        codeFrame = new FieldFrame { Bounds = new Rectangle(S(Margin0), S(TeamDetailY), S(200), S(40)) };
        codeFrame.Wrap(codeBox);
        codeBox.CharacterCasing = CharacterCasing.Upper;
        codeBox.MaxLength = 12;
        teamCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        teamCombo.FlatStyle = FlatStyle.Flat;
        teamCombo.Font = Theme.InputFont;
        teamCombo.Bounds = new Rectangle(S(Margin0), S(TeamDetailY + 6), S(LeftW), teamCombo.PreferredHeight);
        requestable = registry.Teams().Where(t => t.Id != source.TeamId && !registry.IsFull(t.Id)).ToList();
        foreach (TeamRecord t in requestable)
            teamCombo.Items.Add($"{t.Name}  ·  {L.Places(registry.Occupied(t.Id), registry.TeamSize)}");
        if (waiting is not null && requestable.FindIndex(t => t.Id == waiting.Id) is int wi and >= 0)
            teamCombo.SelectedIndex = wi;
        Controls.AddRange([teamNameFrame, codeFrame, teamCombo]);
        teamNameBox.TextChanged += (_, _) => { touched.Add(teamNameBox); Revalidate(); };
        codeBox.TextChanged += (_, _) => { touched.Add(codeBox); Revalidate(); };
        teamCombo.SelectedIndexChanged += (_, _) => Revalidate();

        saveButton.Text = L.T("✓  Сохранить", "✓  Сақтау");
        saveButton.FitWidth();
        cancelButton.Text = L.T("Отмена", "Бас тарту");
        cancelButton.FitWidth();
        saveButton.Height = cancelButton.Height = S(40);
        int by = ClientSize.Height - S(FootH) + (S(FootH) - saveButton.Height) / 2;
        saveButton.Location = new Point(ClientSize.Width - S(Margin0) - saveButton.Width, by);
        cancelButton.Location = new Point(saveButton.Left - S(10) - cancelButton.Width, by);
        saveButton.Click += (_, _) => TrySave();
        Controls.Add(saveButton);
        Controls.Add(cancelButton);
        AcceptButton = saveButton;
        CancelButton = cancelButton;

        nameBox.Text = source.FullName;
        emailBox.Text = source.Email;
        institutionBox.Text = source.Institution;
        datePicker.Value = source.RegisteredAt == default ? DateTime.Now : source.RegisteredAt;
        foreach (Control c in new Control[] { nameBox, emailBox, institutionBox })
        {
            c.TextChanged += (_, _) => { touched.Add(c); Revalidate(); };
        }
        datePicker.ValueChanged += (_, _) => Revalidate();
        SetTeamKind(teamKind);
    }

    /// <summary>Заявка с введёнными значениями (после «Сохранить»).</summary>
    public Participant Result => Collect();

    /// <summary>Выбор в блоке «Команда» (после «Сохранить»).</summary>
    public TeamChoice TeamChoice => teamKind switch
    {
        TeamChoiceKind.Create => new TeamChoice(TeamChoiceKind.Create, Name: teamNameBox.Text),
        TeamChoiceKind.JoinByCode => new TeamChoice(TeamChoiceKind.JoinByCode, Code: codeBox.Text),
        TeamChoiceKind.Request => new TeamChoice(TeamChoiceKind.Request,
            TeamId: teamCombo.SelectedIndex >= 0 ? requestable[teamCombo.SelectedIndex].Id : null),
        TeamChoiceKind.None => TeamChoice.None,
        _ => TeamChoice.Keep
    };

    /// <summary>Ошибки блока «Команда».</summary>
    internal IReadOnlyList<TeamError> TeamErrors => teamErrors;

    /// <summary>Выбор в блоке «Команда» так же, как щелчком и вводом (для утилиты снимков).</summary>
    internal void ChooseTeam(TeamChoiceKind kind, string? text = null, int? teamId = null)
    {
        SetTeamKind(kind);
        if (kind == TeamChoiceKind.Create) teamNameBox.Text = text ?? "";
        if (kind == TeamChoiceKind.JoinByCode) codeBox.Text = text ?? "";
        if (kind == TeamChoiceKind.Request) teamCombo.SelectedIndex = requestable.FindIndex(t => t.Id == teamId);
    }

    private void SetTeamKind(TeamChoiceKind kind)
    {
        teamKind = kind;
        teamNameFrame.Visible = kind == TeamChoiceKind.Create;
        codeFrame.Visible = kind == TeamChoiceKind.JoinByCode;
        teamCombo.Visible = kind == TeamChoiceKind.Request && requestable.Count > 0;
        detailCaption.Text = kind switch
        {
            TeamChoiceKind.Create => L.T("НАЗВАНИЕ КОМАНДЫ *", "КОМАНДА АТАУЫ *"),
            TeamChoiceKind.JoinByCode => L.T("КОД-ПРИГЛАШЕНИЕ *", "ШАҚЫРУ КОДЫ *"),
            TeamChoiceKind.Request => L.T("КОМАНДА СО СВОБОДНЫМ МЕСТОМ *", "БОС ОРНЫ БАР КОМАНДА *"),
            _ => ""
        };
        detailCaption.FitWidth();
        Revalidate();
        if (IsHandleCreated)
        {
            if (kind == TeamChoiceKind.Create) teamNameBox.Focus();
            if (kind == TeamChoiceKind.JoinByCode) codeBox.Focus();
        }
    }

    // Пояснение справа от поля (или на всю ширину, если поля нет) - зависит от выбора.
    private (string Text, Color Color) TeamDetailText()
    {
        int size = registry.TeamSize;
        switch (teamKind)
        {
            case TeamChoiceKind.None:
                return (L.T($"Программа сама добавит участника в команду по навыкам: сначала туда, где не хватает его роли, и так, " +
                            $"чтобы силы команд были равными. В команде до {size} человек (настройки хакатона).",
                        $"Бағдарлама қатысушыны дағдысына қарай командаға өзі қосады: алдымен оның рөлі жетпейтін командаға, " +
                        $"командалар күші тең болатындай. Командада {size} адамға дейін (хакатон баптаулары)."), Theme.Text2);
            case TeamChoiceKind.Create:
                return (L.T("Участник станет капитаном. После сохранения появится код-приглашение - его отправляют друзьям. " +
                            "Запросы на вступление капитан принимает кнопкой «Запросы».",
                        "Қатысушы капитан болады. Сақтағаннан кейін шақыру коды шығады - оны достарына жібереді. " +
                        "Кіру сұраныстарын капитан «Сұраныстар» батырмасымен қабылдайды."), Theme.Text2);
            case TeamChoiceKind.JoinByCode:
                TeamRecord? byCode = registry.FindTeamByCode(codeBox.Text);
                if (byCode is null)
                    return (L.T("Код из 6 знаков, его даёт капитан. Например: BTR-7K2.",
                        "Кодта 6 таңба бар, оны капитан береді. Мысалы: BTR-7K2."), Theme.Muted);
                return (TeamSummary(byCode), teamErrors.Count == 0 ? Theme.GreenDark : Theme.Red);
            case TeamChoiceKind.Request:
                if (requestable.Count == 0)
                    return (L.T("Свободных мест в командах нет. Выберите «Без команды» - программа распределит участника.",
                        "Командаларда бос орын жоқ. «Командасыз» таңдаңыз - бағдарлама қатысушыны бөледі."), Theme.Red);
                if (teamCombo.SelectedIndex < 0)
                    return (L.T("Капитан увидит запрос в окне «Запросы» и примет или отклонит его. До ответа участник без команды.",
                        "Капитан сұранысты «Сұраныстар» терезесінде көріп, қабылдайды не қабылдамайды. Жауапқа дейін қатысушы командасыз."), Theme.Muted);
                return (TeamSummary(requestable[teamCombo.SelectedIndex]) + L.T(" Ответ - в окне «Запросы».", " Жауап - «Сұраныстар» терезесінде."),
                    Theme.Text2);
            default:
                TeamRecord? team = registry.FindTeam(source.TeamId ?? 0);
                if (team is not null)
                    return (TeamSummary(team) + " " + L.T($"Код: {InviteCode.Format(team.Code)}.", $"Коды: {InviteCode.Format(team.Code)}."),
                        Theme.Text2);
                return (L.T("Запрос ждёт ответа капитана. Пока ответа нет, участник без команды.",
                    "Сұраныс капитан жауабын күтуде. Жауап болмаса, қатысушы командасыз."), Theme.Text2);
        }
    }

    // «Байтерек: 2 из 4, капитан Нұрланов Ерасыл, нет ролей: дизайн, аналитика.»
    private string TeamSummary(TeamRecord team)
    {
        List<Participant> members = registry.MembersOf(team.Id).Where(m => m.Status != RegistrationStatus.Cancelled).ToList();
        string captain = members.FirstOrDefault(m => m.Id == team.CaptainId)?.FullName ?? "";
        List<Role> missing = Enum.GetValues<Role>().Where(r => members.All(m => m.Role != r)).ToList();
        string roles = missing.Count == 0 ? L.T("все роли есть", "барлық рөл бар")
            : L.T("нет: ", "жоқ: ") + string.Join(", ", missing.Select(r => L.Role(r).ToLowerInvariant()));
        return L.T($"«{team.Name}»: {L.Places(registry.Occupied(team.Id), registry.TeamSize)}, капитан {captain}, {roles}.",
            $"«{team.Name}»: {L.Places(registry.Occupied(team.Id), registry.TeamSize)}, капитан {captain}, {roles}.");
    }

    /// <summary>Текущие ошибки проверки (для утилиты снимков и тестов окна).</summary>
    internal IReadOnlyList<ValidationError> Errors => errors;

    internal TextBox NameBox => nameBox;
    internal TextBox EmailBox => emailBox;
    internal TextBox InstitutionBox => institutionBox;
    internal DateTimePicker DatePicker => datePicker;

    /// <summary>Выбор роли, уровня и статуса так же, как щелчком по фишке.</summary>
    internal void Choose(Role role, int level, RegistrationStatus status)
    {
        source.Role = role;
        source.Level = level;
        source.Status = status;
        Revalidate();
    }

    /// <summary>Показать подсветку ошибок во всех полях, как после попытки сохранить.</summary>
    internal void TouchAll()
    {
        touched.Add(nameBox);
        touched.Add(emailBox);
        touched.Add(institutionBox);
        touched.Add(teamNameBox);
        touched.Add(codeBox);
        Revalidate();
    }

    private int S(float logical) => Theme.S(this, logical);

    private FieldFrame AddField(string caption, TextBox box, ref float y)
    {
        AddCaption(caption, Margin0, y);
        var frame = new FieldFrame { Bounds = new Rectangle(S(Margin0), S(y + 22), S(LeftW), S(40)) };
        frame.Wrap(box);
        Controls.Add(frame);
        y += 22 + 40 + 20;
        return frame;
    }

    private void AddCaption(string text, float x, float y)
    {
        var caption = new Caption { Text = text, Location = new Point(S(x), S(y)) };
        caption.FitWidth();
        Controls.Add(caption);
    }

    private Chip MakeChip(string text, Color dot, Color checkedFill)
    {
        var chip = new Chip { Text = text, Dot = dot, CheckedFill = checkedFill, FontPx = 13 };
        chip.Height = S(34);
        chip.FitWidth();
        chip.Width += S(6);
        Controls.Add(chip);
        return chip;
    }

    private Participant Collect()
    {
        Participant p = source.Clone();
        p.Id = isNew ? 0 : source.Id;
        p.FullName = nameBox.Text;
        p.Email = emailBox.Text;
        p.Institution = institutionBox.Text;
        p.RegisteredAt = new DateTime(datePicker.Value.Year, datePicker.Value.Month, datePicker.Value.Day,
            datePicker.Value.Hour, datePicker.Value.Minute, 0);
        return p;
    }

    private void Revalidate()
    {
        errors = ParticipantValidator.Validate(Collect(), others);
        teamErrors = registry.CheckTeamChoice(TeamChoice, isNew ? null : source.Id);
        foreach ((TeamChoiceKind kind, Chip chip) in teamChips) chip.Checked = kind == teamKind;
        teamNameFrame.Bad = touched.Contains(teamNameBox) && teamErrors.Count > 0;
        codeFrame.Bad = touched.Contains(codeBox) && teamErrors.Count > 0;
        foreach ((Role role, Chip chip) in roleChips) chip.Checked = role == source.Role;
        foreach ((int level, Chip chip) in levelChips) chip.Checked = level == source.Level;
        foreach ((RegistrationStatus st, Chip chip) in statusChips) chip.Checked = st == source.Status;

        Mark(nameFrame, nameBox, ValidationError.NameEmpty, ValidationError.NameTooLong, ValidationError.NameOneWord);
        Mark(emailFrame, emailBox, ValidationError.EmailEmpty, ValidationError.EmailFormat, ValidationError.EmailDuplicate);
        Mark(institutionFrame, institutionBox, ValidationError.InstitutionTooLong);
        saveButton.Enabled = errors.Count == 0 && teamErrors.Count == 0;
        Invalidate();
    }

    private void Mark(FieldFrame frame, TextBox box, params ValidationError[] own) =>
        frame.Bad = touched.Contains(box) && errors.Any(own.Contains);

    private void TrySave()
    {
        TouchAll();
        if (errors.Count == 0 && teamErrors.Count == 0)
            DialogResult = DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.LightCaption(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        nameBox.Focus();
        nameBox.SelectionStart = nameBox.TextLength;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Theme.Begin(g, this);
        float w = FormW;

        // Шапка с переходом цвета, как баннер главного окна.
        var head = new RectangleF(0, 0, w, HeadH);
        using (var brush = new LinearGradientBrush(new RectangleF(-1, 0, w + 2, HeadH), Theme.VioletDark, Theme.Rose, 0f))
        {
            brush.InterpolationColors = new ColorBlend { Colors = [Theme.VioletDark, Theme.Purple, Theme.Rose], Positions = [0f, 0.5f, 1f] };
            g.FillRectangle(brush, head);
        }
        string title = isNew ? L.T("Новая заявка", "Жаңа өтінім") : L.T($"Заявка № {shownId:00}", $"Өтінім № {shownId:00}");
        Theme.Text(g, title, Theme.Bold(23), Color.White, new RectangleF(Margin0, 12, 520, 34));
        Theme.Text(g, L.T("Поля со звёздочкой * обязательны. Ошибки видны сразу.", "* белгісі бар өрістер міндетті. Қателер бірден көрінеді."),
            Theme.Body(13), Color.FromArgb(225, Color.White), new RectangleF(Margin0, 46, 560, 20));
        string sub = isNew
            ? L.T($"получит номер {shownId:00}", $"нөмірі {shownId:00} болады")
            : L.T("изменение данных", "деректерді өзгерту");
        float sw = Theme.Measure(sub, Theme.Semi(13));
        var tag = new RectangleF(w - Margin0 - sw - 26, (HeadH - 30) / 2, sw + 26, 30);
        Theme.Round(g, tag, 15, Color.FromArgb(50, Color.White));
        Theme.Text(g, sub, Theme.Semi(13), Color.White, tag, StringAlignment.Center);

        foreach ((string text, float x, float y, float hw) in hints)
            Theme.Text(g, text, Theme.Body(12), Theme.Muted, new RectangleF(x, y, hw, 18));

        // Блок «Команда»: светлая подложка и пояснение к выбору.
        Theme.Fill(g, new RectangleF(Margin0, TeamY - 8, w - 2 * Margin0, 1), Theme.Frame);
        (string detail, Color detailColor) = TeamDetailText();
        bool withField = teamNameFrame.Visible || codeFrame.Visible || teamCombo.Visible;
        float dx = withField ? (codeFrame.Visible ? Margin0 + 220 : RightX) : Margin0;
        float dy = withField ? TeamDetailY - 4 : TeamDetailY - 26;
        Theme.Paragraph(g, detail, Theme.Body(13), detailColor, new RectangleF(dx, dy, FormW - Margin0 - dx, 74));

        // Итог проверки: зелёный - можно сохранять, розовый - список ошибок.
        var box = new RectangleF(Margin0, ResultY, FormW - 2 * Margin0, ResultH);
        List<string> problems = errors.Select(L.Error).Concat(teamErrors.Select(L.TeamError)).ToList();
        if (problems.Count == 0)
        {
            Theme.Round(g, box, 14, Theme.Tint(Theme.Green));
            Theme.Badge(g, new RectangleF(box.X + 18, box.Y + (box.Height - 34) / 2, 34, 34), "✓", Theme.Green, Color.White, 16);
            Theme.Text(g, L.T("Заявка готова к сохранению", "Өтінім сақтауға дайын"), Theme.Bold(16), Theme.GreenDark,
                new RectangleF(box.X + 66, box.Y + 22, box.Width - 90, 24));
            Theme.Text(g, L.T("Нажмите «Сохранить» или Enter.", "«Сақтау» немесе Enter басыңыз."), Theme.Body(13), Theme.GreenDark,
                new RectangleF(box.X + 66, box.Y + 48, box.Width - 90, 20));
        }
        else
        {
            Theme.Round(g, box, 14, Theme.Wash(Theme.Red, 0.92f));
            Theme.Badge(g, new RectangleF(box.X + 18, box.Y + 16, 28, 28), "!", Theme.Red, Color.White, 15);
            Theme.Text(g, L.T("Что исправить:", "Нені түзету керек:"), Theme.Bold(14), Theme.Red, new RectangleF(box.X + 56, box.Y + 18, 300, 24));
            const int shown = 4;
            for (int i = 0; i < Math.Min(problems.Count, shown); i++)
            {
                float col = i % 2 == 0 ? box.X + 56 : box.X + box.Width / 2 + 16;
                float row = box.Y + 46 + (i / 2) * 20;
                Theme.Text(g, "• " + problems[i], Theme.Body(13), Theme.Ink, new RectangleF(col, row, box.Width / 2 - 70, 20));
            }
        }

        Theme.Fill(g, new RectangleF(0, FormH - FootH, w, FootH), Theme.Back);
        Theme.Fill(g, new RectangleF(0, FormH - FootH, w, 1), Theme.Frame);
        Theme.Text(g, L.T("Esc - отмена, Enter - сохранить", "Esc - бас тарту, Enter - сақтау"), Theme.Body(12), Theme.Muted,
            new RectangleF(Margin0, FormH - FootH, 300, FootH));
    }
}
