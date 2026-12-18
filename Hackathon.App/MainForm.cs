using System.Reflection;
using System.Text;
using Hackathon.App.Ui;
using Hackathon.Core;

namespace Hackathon.App;

/// <summary>
/// Главное окно: вкладка «Заявки» (таблица, отбор, карточка) и вкладка «Команды» (формирование и сравнение).
/// Вся обработка данных - в библиотеке Hackathon.Core; окно только показывает её результаты.
/// </summary>
internal sealed class MainForm : Form
{
    private const float LogicalW = 1280f;
    private const float LogicalH = 800f;
    /// <summary>Отступ содержимого от края окна; у элементов с тенью - на 6 точек меньше.</summary>
    private const float Edge = 14f;
    private const float SideW = 312f;

    // Данные
    private IRegistryStorage storage;
    private string path;
    private Registry registry = new();
    private bool dirty;
    private List<Team> teams = [];
    private int builtSize;
    private int seed = 1;
    private bool teamsStale;
    private bool exported;
    private Role? roleFilter;
    private RegistrationStatus? statusFilter;
    private int? levelFilter;

    // Шапка, вкладки, подвал
    private readonly HeaderBar header = new();
    private readonly LangSwitch langSwitch = new();
    private readonly SoftButton openButton = new() { Kind = ButtonKind.OnBanner, FontPx = 13 };
    private readonly SoftButton saveButton = new() { Kind = ButtonKind.OnBanner, FontPx = 13 };
    private readonly SoftButton requestsButton = new() { Kind = ButtonKind.OnBanner, FontPx = 13 };
    private readonly SoftButton addButton = new() { Kind = ButtonKind.BannerWhite, FontPx = 14, PadX = 18 };
    private readonly SoftButton helpButton = new() { Kind = ButtonKind.OnBanner, FontPx = 15, PadX = 0 };
    private readonly TabStrip tabs = new();
    private readonly HintBar hint = new();
    private readonly Panel body = new() { BackColor = Theme.Back };
    private readonly FooterBar footer = new();
    private readonly System.Windows.Forms.Timer flashTimer = new() { Interval = 4000 };
    private readonly ToolTip tips = new() { InitialDelay = 400 };

    // Вкладка «Заявки»
    private readonly Panel requestsPage = new() { BackColor = Theme.Back };
    private readonly FieldFrame searchFrame = new();
    private readonly TextBox searchBox = new();
    private readonly Caption statusCaption = new(), roleCaption = new(), levelCaption = new();
    private readonly List<(Chip Chip, RegistrationStatus? Value)> statusChips = [];
    private readonly List<(Chip Chip, Role? Value)> roleChips = [];
    private readonly List<(Chip Chip, int? Value)> levelChips = [];
    private readonly DataGridView grid = new();
    private readonly SoftButton confirmButton = new() { Kind = ButtonKind.Success, FontPx = 14 };
    private readonly SoftButton editButton = new() { Kind = ButtonKind.Outline, FontPx = 13 };
    private readonly SoftButton deleteButton = new() { Kind = ButtonKind.Danger, FontPx = 13 };
    private readonly SideBoard side;

    // Вкладка «Команды»
    private readonly Panel teamsPage = new() { BackColor = Theme.Back };
    private readonly StepsLine steps = new();
    private readonly SoftButton sizeButton = new() { Kind = ButtonKind.Outline, FontPx = 13 };
    private readonly SoftButton buildButton = new() { Kind = ButtonKind.Primary, FontPx = 15, PadX = 22 };
    private readonly SoftButton shuffleButton = new() { Kind = ButtonKind.Outline, FontPx = 13 };
    private readonly SoftButton exportButton = new() { Kind = ButtonKind.Outline, FontPx = 13 };
    private readonly SoftButton captainsButton = new() { Kind = ButtonKind.Outline, FontPx = 13 };
    private readonly NoteBox note = new();
    private readonly Panel boardScroll = new() { AutoScroll = true, BackColor = Theme.Back };
    private readonly TeamBoard board = new();

    public MainForm(string dataPath, bool kz)
    {
        path = Path.GetFullPath(dataPath);
        storage = new JsonRegistryStorage(path);
        L.Kz = kz;

        AutoScaleMode = AutoScaleMode.None;
        BackColor = Theme.Back;
        DoubleBuffered = true;
        Icon = Theme.AppIcon();
        KeyPreview = true;
        ClientSize = new Size(S(LogicalW), S(LogicalH));
        MinimumSize = new Size(S(1200), S(760));
        StartPosition = FormStartPosition.CenterScreen;

        side = new SideBoard(confirmButton, editButton, deleteButton) { Dock = DockStyle.Right, Width = S(SideW) };
        BuildHeader();
        BuildRequestsPage();
        BuildTeamsPage();

        body.Controls.Add(requestsPage);
        body.Controls.Add(teamsPage);
        requestsPage.Dock = teamsPage.Dock = DockStyle.Fill;
        teamsPage.Visible = false;

        tabs.SelectedChanged += (_, _) => ShowTab(tabs.SelectedIndex);
        footer.Dock = DockStyle.Bottom;
        Controls.Add(body);
        Controls.Add(tabs);
        Controls.Add(hint);
        Controls.Add(footer);
        Controls.Add(header);
        flashTimer.Tick += (_, _) => { flashTimer.Stop(); footer.Flash = ""; footer.Invalidate(); };

        LoadData(storage, showErrors: true);
        ApplyLanguage();
    }

    /// <summary>Есть несохранённые изменения.</summary>
    internal bool Dirty => dirty;

    private int S(float logical) => Theme.S(this, logical);

    // ------------------------------------------------------------------ построение окна

    private void BuildHeader()
    {
        langSwitch.Changed += (_, _) => SetLanguage(langSwitch.Kz);
        openButton.Click += (_, _) => OpenFile();
        saveButton.Click += (_, _) => SaveFile();
        addButton.Click += (_, _) => AddParticipant();
        requestsButton.Click += (_, _) => ShowRequests();
        helpButton.Click += (_, _) => ShowHelp();
        helpButton.Text = "?";
        helpButton.Width = helpButton.Height;
        header.RightControls.AddRange([langSwitch, openButton, saveButton, requestsButton, addButton, helpButton]);
        header.Controls.AddRange([langSwitch, openButton, saveButton, requestsButton, addButton, helpButton]);
    }

    private void BuildRequestsPage()
    {
        var card = new CardPanel { Dock = DockStyle.Fill };
        card.SetInner(16, 14, 16, 6);
        var filters = new Panel { Dock = DockStyle.Top, Height = S(86), BackColor = Color.White };

        searchFrame.Bounds = new Rectangle(0, 0, S(260), S(34));
        searchFrame.Wrap(searchBox);
        searchBox.TextChanged += (_, _) => RefreshGrid(SelectedId());
        filters.Controls.Add(searchFrame);

        filters.Controls.Add(roleCaption);
        AddChip(filters, roleChips, null, Color.Empty, v => roleFilter = v);
        foreach (Role role in Enum.GetValues<Role>())
            AddChip(filters, roleChips, role, Theme.RoleColor(role), v => roleFilter = v);
        filters.Controls.Add(statusCaption);
        AddChip(filters, statusChips, null, Color.Empty, v => statusFilter = v);
        foreach (RegistrationStatus st in new[] { RegistrationStatus.Pending, RegistrationStatus.Confirmed, RegistrationStatus.Cancelled })
            AddChip(filters, statusChips, st, Theme.StatusColor(st), v => statusFilter = v);
        filters.Controls.Add(levelCaption);
        AddChip(filters, levelChips, null, Color.Empty, v => levelFilter = v);
        for (int level = Participant.MinLevel; level <= Participant.MaxLevel; level++)
            AddChip(filters, levelChips, level, Color.Empty, v => levelFilter = v).Level = level;

        SetupGrid();
        grid.Dock = DockStyle.Fill;
        card.Controls.Add(grid);
        card.Controls.Add(filters);

        confirmButton.Click += (_, _) => ConfirmSelected();
        editButton.Click += (_, _) => EditSelected();
        deleteButton.Click += (_, _) => DeleteSelected();
        requestsPage.Controls.Add(card);
        requestsPage.Controls.Add(side);
    }

    private Chip AddChip<T>(Panel parent, List<(Chip, T?)> group, T? value, Color dot, Action<T?> apply) where T : struct
    {
        var chip = new Chip { Dot = dot };
        chip.Click += (_, _) =>
        {
            apply(value);
            UpdateChips();
            RefreshGrid(SelectedId());
        };
        group.Add((chip, value));
        parent.Controls.Add(chip);
        return chip;
    }

    private void SetupGrid()
    {
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = Color.White;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.AllowUserToResizeRows = false;
        grid.AllowUserToOrderColumns = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = S(34);
        grid.RowTemplate.Height = S(53);
        grid.Font = Theme.InputFont;
        grid.ScrollBars = ScrollBars.Vertical;
        grid.StandardTab = true;
        grid.ShowCellToolTips = false;
        // Двойная буферизация убирает мерцание при прокрутке (свойство закрыто, включается через отражение).
        typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(grid, true);

        (string Name, float Width, float Fill)[] columns =
        [
            ("id", 48, 0), ("name", 0, 58), ("inst", 0, 34), ("team", 0, 36), ("role", 116, 0),
            ("level", 76, 0), ("status", 146, 0), ("date", 58, 0)
        ];
        foreach ((string name, float width, float fill) in columns)
        {
            var col = new DataGridViewTextBoxColumn { Name = name, SortMode = DataGridViewColumnSortMode.NotSortable };
            if (fill > 0)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                col.FillWeight = fill;
            }
            else
            {
                col.Width = S(width);
                col.Resizable = DataGridViewTriState.False;
            }
            grid.Columns.Add(col);
        }

        grid.CellPainting += PaintCell;
        grid.Paint += PaintEmptyGrid;
        grid.SelectionChanged += (_, _) => RefreshSide();
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.Handled = e.SuppressKeyPress = true; EditSelected(); }
            if (e.KeyCode == Keys.Delete) { e.Handled = true; DeleteSelected(); }
        };
    }

    private void BuildTeamsPage()
    {
        var tools = new CardPanel { Dock = DockStyle.Top, Height = S(6 + 14 + 28 + 12 + 40 + 10 + 38 + 16 + 10) };
        tools.SetInner(18, 14, 18, 16);
        sizeButton.Click += (_, _) => ShowSettings();
        buildButton.Icon = "⚡";
        buildButton.Click += (_, _) => BuildTeams();
        shuffleButton.Click += (_, _) => { seed = Random.Shared.Next(1, int.MaxValue); BuildTeams(); };
        exportButton.Click += (_, _) => ExportTeams();
        captainsButton.Click += (_, _) => ShowCaptains();
        tools.Controls.AddRange([steps, sizeButton, buildButton, shuffleButton, exportButton, captainsButton, note]);
        tools.Layout += (_, _) => LayoutToolbar(tools);

        var spacer = new Panel { Dock = DockStyle.Top, Height = S(4), BackColor = Theme.Back };
        boardScroll.Dock = DockStyle.Fill;
        boardScroll.Controls.Add(board);
        boardScroll.Resize += (_, _) => FitBoard();

        teamsPage.Controls.Add(boardScroll);
        teamsPage.Controls.Add(spacer);
        teamsPage.Controls.Add(tools);
    }

    private void LayoutToolbar(Panel tools)
    {
        int x0 = tools.Padding.Left, y0 = tools.Padding.Top;
        steps.SetBounds(x0, y0, tools.Width - tools.Padding.Horizontal, steps.Height);
        int y = steps.Bottom + S(12);
        int h = S(40);
        sizeButton.Height = buildButton.Height = shuffleButton.Height = exportButton.Height = captainsButton.Height = h;
        sizeButton.Location = new Point(x0, y);
        buildButton.Location = new Point(sizeButton.Right + S(16), y);
        shuffleButton.Location = new Point(buildButton.Right + S(10), y);
        exportButton.Location = new Point(shuffleButton.Right + S(24), y);
        captainsButton.Location = new Point(exportButton.Right + S(10), y);
        note.Location = new Point(x0, y + h + S(10));
    }

    private void FitBoard()
    {
        int width = boardScroll.ClientSize.Width;
        if (board.Width != width)
            board.Width = width;
        board.UpdateHeight();
    }

    // ------------------------------------------------------------------ язык

    internal void SetLanguage(bool kz)
    {
        L.Kz = kz;
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        langSwitch.Kz = L.Kz;
        header.Title = L.T("Регистрация на хакатон", "Хакатонға тіркеу");
        header.Subtitle = L.T("Заявки, свои команды и распределение по навыкам · Oskemen Hub",
            "Өтінімдер, өз командалары және дағды бойынша бөлу · Oskemen Hub");
        SetButton(openButton, L.T("Открыть", "Ашу"));
        SetButton(saveButton, L.T("Сохранить", "Сақтау"));
        SetButton(addButton, L.T("＋ Новая заявка", "＋ Жаңа өтінім"));
        SetButton(confirmButton, L.T("✓  Подтвердить заявку", "✓  Өтінімді растау"));
        SetButton(editButton, L.T("✎  Изменить", "✎  Өзгерту"));
        SetButton(deleteButton, L.T("Удалить", "Жою"));
        SetButton(buildButton, L.T("Распределить участников без команды", "Командасыздарды бөлу"));
        SetButton(shuffleButton, L.T("↻  Другой вариант", "↻  Басқа нұсқа"));
        SetButton(exportButton, L.T("Сохранить состав в файл", "Құрамды файлға сақтау"));
        SetButton(captainsButton, L.T("✉  Контакты для капитанов", "✉  Капитандарға байланыс"));
        header.PerformLayout();
        tips.SetToolTip(openButton, L.T("Открыть другой файл заявок (Ctrl+O)", "Басқа өтінімдер файлын ашу (Ctrl+O)"));
        tips.SetToolTip(saveButton, L.T("Сохранить заявки в файл (Ctrl+S)", "Өтінімдерді файлға сақтау (Ctrl+S)"));
        tips.SetToolTip(addButton, L.T("Добавить нового участника (Ctrl+N)", "Жаңа қатысушы қосу (Ctrl+N)"));
        tips.SetToolTip(helpButton, L.T("Как пользоваться программой (F1)", "Бағдарламаны қалай қолдану керек (F1)"));
        tips.SetToolTip(langSwitch, L.T("Язык интерфейса (Ctrl+L)", "Интерфейс тілі (Ctrl+L)"));
        tips.SetToolTip(sizeButton, L.T("Настройки хакатона: сколько человек в команде", "Хакатон баптаулары: командада неше адам"));
        tips.SetToolTip(requestsButton, L.T("Запросы на вступление в свои команды (Ctrl+R)", "Өз командаларына кіру сұраныстары (Ctrl+R)"));
        tips.SetToolTip(shuffleButton, L.T("Распределить ещё раз: среди равных по навыкам выбор случайный",
            "Қайта бөлу: дағдысы тең адамдар арасында таңдау кездейсоқ"));
        tips.SetToolTip(captainsButton, L.T("Кого программа добавила в свои команды - с почтой для связи",
            "Бағдарлама өз командаларына кімді қосты - байланыс поштасымен"));

        searchBox.PlaceholderText = L.T("Найти: фамилия, почта, вуз", "Іздеу: тегі, пошта, оқу орны");
        SetCaption(statusCaption, L.T("СТАТУС", "МӘРТЕБЕ"));
        SetCaption(roleCaption, L.T("РОЛЬ", "РӨЛ"));
        SetCaption(levelCaption, L.T("УРОВЕНЬ", "ДЕҢГЕЙ"));
        string all = L.T("Все", "Бәрі");
        foreach ((Chip chip, RegistrationStatus? st) in statusChips) { chip.Text = st is null ? all : L.Status(st.Value); chip.FitWidth(); }
        foreach ((Chip chip, Role? role) in roleChips) { chip.Text = role is null ? all : L.Role(role.Value); chip.FitWidth(); }
        foreach ((Chip chip, int? level) in levelChips) { chip.Text = level is null ? all : L.LevelTitle(level.Value); chip.FitWidth(); }
        LayoutFilters();

        string[] heads = L.Kz
            ? ["№", "ҚАТЫСУШЫ", "ОҚУ ОРНЫ", "КОМАНДА", "РӨЛ", "ДЕҢГЕЙ", "МӘРТЕБЕ", "КҮНІ"]
            : ["№", "УЧАСТНИК", "ЗАВЕДЕНИЕ", "КОМАНДА", "РОЛЬ", "УРОВЕНЬ", "СТАТУС", "ДАТА"];
        for (int i = 0; i < heads.Length; i++)
            grid.Columns[i].HeaderText = heads[i];

        steps.Steps.Clear();
        steps.Steps.AddRange([L.T("Подтвердите заявки", "Өтінімдерді растаңыз"), L.T("Ответьте на запросы", "Сұраныстарға жауап беріңіз"),
            L.T("Распределите участников без команды", "Командасыздарды бөліңіз"), L.T("Сохраните состав и контакты", "Құрам мен байланысты сақтаңыз")]);
        footer.LevelCaption = L.T("уровень:", "деңгей:");
        footer.LevelNames = [L.Level(1), L.Level(2), L.Level(3)];
        board.EmptyTitle = L.T("Команды ещё не собраны", "Командалар әлі құрылған жоқ");
        RefreshAll(SelectedId());
        UpdateHint();
        Invalidate(true);
    }

    private static void SetButton(SoftButton button, string text)
    {
        button.Text = text;
        button.FitWidth();
    }

    private static void SetCaption(Caption caption, string text)
    {
        caption.Text = text;
        caption.FitWidth();
    }

    private void LayoutFilters()
    {
        int gap = S(6);
        int chipY = (searchFrame.Height - roleChips[0].Chip.Height) / 2;
        int x = searchFrame.Right + S(18);
        roleCaption.Location = new Point(x, chipY + (roleChips[0].Chip.Height - roleCaption.Height) / 2);
        x = roleCaption.Right + S(6);
        foreach ((Chip chip, _) in roleChips) { chip.Location = new Point(x, chipY); x = chip.Right + gap; }

        int row2 = searchFrame.Bottom + S(14);
        statusCaption.Location = new Point(0, row2 + (statusChips[0].Chip.Height - statusCaption.Height) / 2);
        x = statusCaption.Right + S(6);
        foreach ((Chip chip, _) in statusChips) { chip.Location = new Point(x, row2); x = chip.Right + gap; }
        x += S(14);
        levelCaption.Location = new Point(x, row2 + (levelChips[0].Chip.Height - levelCaption.Height) / 2);
        x = levelCaption.Right + S(6);
        foreach ((Chip chip, _) in levelChips) { chip.Location = new Point(x, row2); x = chip.Right + gap; }
    }

    // ------------------------------------------------------------------ раскладка

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        if (tabs is null || body is null || hint is null)
            return;
        int edge = S(Edge);
        int width = ClientSize.Width - 2 * edge;
        header.SetBounds(edge, S(8), width, header.Height);
        int top = header.Top + S(4 + HeaderBar.BannerH + 4);
        tabs.Location = new Point(edge, top);
        hint.SetBounds(tabs.Right, top, ClientSize.Width - edge - tabs.Right, tabs.Height);
        body.SetBounds(edge, tabs.Bottom - S(4), width, footer.Top - S(2) - (tabs.Bottom - S(4)));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Native.LightCaption(Handle);
    }

    // ------------------------------------------------------------------ таблица

    private void PaintCell(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        e.Handled = true;
        Graphics g = e.Graphics!;
        GraphicsStateHelper(g, e.CellBounds, (w, h) =>
        {
            if (e.RowIndex < 0)
            {
                Theme.Fill(g, new RectangleF(0, 0, w, h), Color.White);
                Theme.Text(g, grid.Columns[e.ColumnIndex].HeaderText, Theme.Semi(11), Theme.Muted, new RectangleF(10, 0, w - 12, h));
                Theme.Fill(g, new RectangleF(0, h - 1, w, 1), Theme.Line);
                return;
            }
            var p = (Participant)grid.Rows[e.RowIndex].Tag!;
            bool selected = grid.Rows[e.RowIndex].Selected;
            string column = grid.Columns[e.ColumnIndex].Name;
            Theme.Fill(g, new RectangleF(0, 0, w, h), Color.White);
            if (selected)
            {
                // Выделение строки - скруглённая полоса: левый край скруглён в первой ячейке, правый - в последней.
                RectangleF band = column switch
                {
                    "id" => new RectangleF(0, 2, w + 20, h - 4),
                    "date" => new RectangleF(-20, 2, w + 20, h - 4),
                    _ => new RectangleF(-20, 2, w + 40, h - 4)
                };
                Theme.Round(g, band, 10, Theme.Selected);
                if (column == "id")
                    Theme.Round(g, new RectangleF(0, 4, 4, h - 8), 2, Theme.Violet);
            }
            else
            {
                Theme.Fill(g, new RectangleF(0, h - 1, w, 1), Theme.Line);
            }
            bool cancelled = p.Status == RegistrationStatus.Cancelled;
            Color text = cancelled ? Theme.Faint : Theme.Ink;
            switch (column)
            {
                case "id":
                    Theme.Text(g, p.Id.ToString("00"), Theme.Number(13), Theme.Muted, new RectangleF(12, 0, w - 12, h));
                    break;
                case "name":
                    Theme.Avatar(g, 6, (h - 34) / 2, 34, p.FullName, cancelled ? Theme.Grey : Theme.RoleColor(p.Role));
                    Theme.Text(g, p.FullName, Theme.Semi(14), text, new RectangleF(50, 8, w - 54, 20), strike: cancelled);
                    Theme.Text(g, p.Email, Theme.Body(12), Theme.Muted, new RectangleF(50, 28, w - 54, 17));
                    break;
                case "team":
                    DrawTeamCell(g, p, w, h, cancelled);
                    break;
                case "inst":
                    if (p.Institution.Length > 0)
                        Theme.Text(g, p.Institution, Theme.Body(13), text, new RectangleF(10, 0, w - 14, h));
                    else
                        Theme.Text(g, L.T("не указано", "көрсетілмеген"), Theme.Italic(13), Theme.Faint, new RectangleF(10, 0, w - 14, h));
                    break;
                case "role":
                    Theme.Pill(g, 10, (h - 22) / 2, L.Role(p.Role), cancelled ? Theme.Grey : Theme.RoleColor(p.Role));
                    break;
                case "level":
                    Theme.Level(g, 12, (h - 9) / 2, p.Level);
                    break;
                case "status":
                    Theme.Pill(g, 10, (h - 22) / 2, L.Status(p.Status), Theme.StatusColor(p.Status));
                    break;
                case "date":
                    Theme.Text(g, p.RegisteredAt.ToString("dd.MM"), Theme.Number(13), Theme.Muted, new RectangleF(8, 0, w - 10, h));
                    break;
            }
        });
    }

    /// <summary>Рисование в логических точках внутри ячейки.</summary>
    private void GraphicsStateHelper(Graphics g, Rectangle bounds, Action<float, float> draw)
    {
        var state = g.Save();
        g.SetClip(bounds);
        g.TranslateTransform(bounds.X, bounds.Y);
        Theme.Begin(g, this);
        float k = Theme.Scale(this);
        draw(bounds.Width / k, bounds.Height / k);
        g.Restore(state);
    }

    private void PaintEmptyGrid(object? sender, PaintEventArgs e)
    {
        if (grid.Rows.Count > 0)
            return;
        var area = new Rectangle(0, grid.ColumnHeadersHeight, grid.Width, grid.Height - grid.ColumnHeadersHeight);
        GraphicsStateHelper(e.Graphics, area, (w, h) =>
        {
            Theme.Fill(e.Graphics, new RectangleF(0, 0, w, h), Color.White);
            bool emptyRegistry = registry.Count == 0;
            string title = emptyRegistry ? L.T("Заявок пока нет", "Өтінімдер әзірге жоқ") : L.T("Ничего не найдено", "Ештеңе табылмады");
            string text = emptyRegistry
                ? L.T("Нажмите «＋ Новая заявка» вверху или откройте файл.", "Жоғарыдағы «＋ Жаңа өтінім» батырмасын басыңыз немесе файлды ашыңыз.")
                : L.T("Измените текст поиска или нажмите «Все» в фильтрах.", "Іздеу мәтінін өзгертіңіз немесе сүзгіде «Бәрі» басыңыз.");
            Theme.Badge(e.Graphics, new RectangleF(w / 2 - 24, 40, 48, 48), emptyRegistry ? "＋" : "?", Theme.Selected, Theme.Violet, 22);
            Theme.Text(e.Graphics, title, Theme.Bold(18), Theme.Ink, new RectangleF(0, 98, w, 28), StringAlignment.Center);
            Theme.Text(e.Graphics, text, Theme.Body(13), Theme.Muted, new RectangleF(20, 128, w - 40, 22), StringAlignment.Center);
        });
    }

    // ------------------------------------------------------------------ обновление экрана

    private ParticipantFilter CurrentFilter() => new(roleFilter, levelFilter, statusFilter, searchBox.Text);

    private int? SelectedId() =>
        grid.SelectedRows.Count > 0 ? ((Participant)grid.SelectedRows[0].Tag!).Id : null;

    private Participant? SelectedParticipant() =>
        grid.SelectedRows.Count > 0 ? (Participant)grid.SelectedRows[0].Tag! : null;

    private void RefreshAll(int? selectId)
    {
        UpdateChips();
        RefreshGrid(selectId);
        RefreshTeamsUi();
        UpdateTitle();
    }

    private void UpdateChips()
    {
        foreach ((Chip chip, RegistrationStatus? v) in statusChips) chip.Checked = v == statusFilter;
        foreach ((Chip chip, Role? v) in roleChips) chip.Checked = v == roleFilter;
        foreach ((Chip chip, int? v) in levelChips) chip.Checked = v == levelFilter;
    }

    private void RefreshGrid(int? selectId)
    {
        List<Participant> rows = registry.Filter(CurrentFilter());
        grid.SuspendLayout();
        grid.Rows.Clear();
        foreach (Participant p in rows)
        {
            int index = grid.Rows.Add(p.Id, p.FullName, p.Institution, registry.TeamNameOf(p) ?? "", L.Role(p.Role), p.Level, L.Status(p.Status),
                p.RegisteredAt.ToString("dd.MM"));
            grid.Rows[index].Tag = p;
        }
        grid.ResumeLayout();
        grid.ClearSelection();
        DataGridViewRow? target = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((Participant)r.Tag!).Id == selectId)
                                  ?? (grid.Rows.Count > 0 ? grid.Rows[0] : null);
        if (target is not null)
        {
            target.Selected = true;
            grid.CurrentCell = target.Cells[0];
        }
        grid.Invalidate();
        RefreshSide();
        RefreshFooter();
        RefreshTabs();
    }

    private void RefreshSide()
    {
        Participant? p = SelectedParticipant();
        bool muted = false;
        side.TeamText = p is null ? "" : TeamLine(p, out muted);
        side.TeamMuted = muted;
        side.Refresh(registry.CountByStatus(), registry.ConfirmedByRole(), p);
    }

    // «Байтерек, капитан», «ждёт ответа: Байтерек» или «без команды».
    private string TeamLine(Participant p, out bool muted)
    {
        muted = false;
        TeamRecord? team = p.TeamId is int id ? registry.FindTeam(id) : null;
        if (team is not null)
            return team.CaptainId == p.Id ? L.T($"★ {team.Name}, капитан", $"★ {team.Name}, капитан") : team.Name;
        muted = true;
        TeamRecord? waiting = registry.WaitingFor(p.Id);
        return waiting is not null ? L.T($"ждёт ответа: {waiting.Name}", $"жауап күтуде: {waiting.Name}") : L.T("без команды", "командасыз");
    }

    // Ячейка «Команда»: цветной квадрат и название (звезда - капитан), ждущий ответа или «без команды».
    private void DrawTeamCell(Graphics g, Participant p, float w, float h, bool cancelled)
    {
        TeamRecord? team = p.TeamId is int id ? registry.FindTeam(id) : null;
        if (team is not null)
        {
            int number = registry.Teams().FindIndex(t => t.Id == team.Id) + 1;
            Color c = cancelled ? Theme.Grey : Theme.TeamColor(number);
            Theme.Round(g, new RectangleF(10, (h - 12) / 2, 12, 12), 4, c);
            string text = (team.CaptainId == p.Id ? "★ " : "") + team.Name;
            Theme.Text(g, text, Theme.Semi(13), cancelled ? Theme.Faint : Theme.Ink, new RectangleF(28, 0, w - 32, h));
            return;
        }
        TeamRecord? waiting = registry.WaitingFor(p.Id);
        string label = waiting is not null ? L.T($"ждёт: {waiting.Name}", $"күтуде: {waiting.Name}") : L.T("без команды", "командасыз");
        Theme.Text(g, label, Theme.Italic(12), waiting is not null ? Theme.Orange : Theme.Faint, new RectangleF(10, 0, w - 14, h));
    }

    private void RefreshTabs()
    {
        int waiting = registry.PendingRequests().Count;
        string requestsText = waiting > 0 ? L.T($"Запросы · {waiting}", $"Сұраныстар · {waiting}") : L.T("Запросы", "Сұраныстар");
        if (requestsButton.Text != requestsText)
        {
            SetButton(requestsButton, requestsText);
            header.PerformLayout();
            header.Invalidate();
        }
        tabs.SetItems((L.T("① Заявки", "① Өтінімдер"), registry.Count.ToString()),
            (L.T("② Команды", "② Командалар"), teams.Count > 0 ? teams.Count.ToString() : "–"));
        PerformLayout();
    }

    private void UpdateHint()
    {
        if (tabs.SelectedIndex == 0)
        {
            hint.Title = L.T("Заявки.", "Өтінімдер.");
            hint.Text = L.T("Добавьте участников и подтвердите их - в команды попадают только заявки со статусом «Подтверждена». " +
                            "Двойной щелчок по строке - изменить.",
                "Қатысушыларды қосып, растаңыз - командаларға тек «Расталды» мәртебесі бар өтінімдер кіреді. " +
                "Жолды екі рет басу - өзгерту.");
        }
        else
        {
            hint.Title = L.T("Команды.", "Командалар.");
            hint.Text = L.T("Свои команды остаются как есть. Программа дополняет их и собирает новые из участников без команды - " +
                            "по ролям и уровню, сила команд почти равная.",
                "Өз командалары сол күйі қалады. Бағдарлама оларды толықтырып, командасыз қатысушылардан жаңаларын құрады - " +
                "рөл мен деңгей бойынша, командалар күші шамамен тең.");
        }
        hint.Invalidate();
    }

    private void RefreshFooter()
    {
        footer.Items.Clear();
        footer.Items.Add(("", ShortPath()));
        if (tabs.SelectedIndex == 0)
        {
            footer.Items.Add((L.T("заявок:", "өтінім:"), registry.Count.ToString()));
            footer.Items.Add((L.T("показано:", "көрсетілді:"), grid.Rows.Count.ToString()));
            footer.LevelLegend = true;
        }
        else
        {
            footer.Items.Add((L.T("команд:", "команда:"), teams.Count.ToString()));
            footer.Items.Add((L.T("не все роли:", "рөл толық емес:"), teams.Count(t => t.StillMissing().Count > 0).ToString()));
            footer.LevelLegend = false;
            footer.RightText = L.T("F1 - справка", "F1 - анықтама");
        }
        footer.Invalidate();
    }

    private string ShortPath()
    {
        string? dir = Path.GetFileName(Path.GetDirectoryName(path));
        return string.IsNullOrEmpty(dir) ? Path.GetFileName(path) : Path.Combine(dir, Path.GetFileName(path));
    }

    private void UpdateTitle() =>
        Text = L.T("Регистрация на хакатон", "Хакатонға тіркеу") + " - " + Path.GetFileName(path) + (dirty ? " *" : "");

    private void RefreshTeamsUi()
    {
        List<Participant> confirmed = registry.All().Where(p => p.Status == RegistrationStatus.Confirmed).ToList();
        var waitingIds = registry.PendingRequests().Select(r => r.ParticipantId).ToHashSet();
        int own = registry.Teams().Count;
        int free = confirmed.Count(p => p.TeamId is null && !waitingIds.Contains(p.Id));
        int waiting = confirmed.Count(p => waitingIds.Contains(p.Id));
        string waitingText = waiting > 0 ? L.T($" · ждут ответа капитана: {waiting}", $" · капитан жауабын күтуде: {waiting}") : "";
        if (teams.Count > 0 && teamsStale)
        {
            note.Accent = Theme.Red;
            note.Text = registry.TeamSize != builtSize
                ? L.T("Размер команды изменён - нажмите «Распределить» ещё раз", "Команда өлшемі өзгерді - «Бөлу» қайта басыңыз")
                : L.T("Заявки или команды изменились - нажмите «Распределить» ещё раз",
                    "Өтінімдер не командалар өзгерді - «Бөлу» қайта басыңыз");
        }
        else if (teams.Count > 0)
        {
            int added = teams.Sum(t => t.AddedIds.Count);
            note.Accent = Theme.Green;
            note.Text = L.T($"Своих команд: {teams.Count(t => t.IsOwn)} (дополнено людьми: {added}) · новых: {teams.Count(t => !t.IsOwn)}" +
                            $" · разница сил новых: {TeamBuilder.Spread(teams.Where(t => !t.IsOwn).ToList())}{waitingText}",
                $"Өз командалары: {teams.Count(t => t.IsOwn)} (қосылған адам: {added}) · жаңа: {teams.Count(t => !t.IsOwn)}" +
                $" · жаңалар күш айырмасы: {TeamBuilder.Spread(teams.Where(t => !t.IsOwn).ToList())}{waitingText}");
        }
        else
        {
            note.Accent = Theme.Violet;
            note.Text = L.T($"Подтверждено: {confirmed.Count} · своих команд: {own} · без команды: {free}{waitingText}",
                $"Расталған: {confirmed.Count} · өз командалары: {own} · командасыз: {free}{waitingText}");
        }
        note.FitWidth();
        note.Parent?.PerformLayout();
        board.EmptyText = confirmed.Count == 0
            ? L.T("Нет подтверждённых заявок - распределять некого. Подтвердите заявки на вкладке «Заявки».",
                "Расталған өтінім жоқ - бөлетін адам жоқ. «Өтінімдер» қойындысында өтінімдерді растаңыз.")
            : L.T($"Нажмите «Распределить участников без команды»: свои команды останутся, неполные будут дополнены, " +
                  $"из остальных {free} человек программа соберёт новые команды.",
                $"«Командасыздарды бөлу» басыңыз: өз командалары қалады, толық еместері толықтырылады, " +
                $"қалған {free} адамнан бағдарлама жаңа командалар құрады.");
        steps.Done = confirmed.Count == 0 ? 0
            : teams.Count > 0 && !teamsStale ? (exported ? 4 : 3)
            : registry.PendingRequests().Count > 0 ? 1 : 2;
        steps.Invalidate();
        exportButton.Enabled = teams.Count > 0;
        shuffleButton.Enabled = teams.Count > 0;
        captainsButton.Enabled = teams.Any(t => t.IsOwn) && !teamsStale;
        buildButton.Enabled = confirmed.Count > 0;
        SetButton(sizeButton, L.T($"⚙  В команде до {registry.TeamSize} чел.", $"⚙  Командада {registry.TeamSize} адамға дейін"));
        board.TeamSize = registry.TeamSize;
        board.SetTeams(teams);
        FitBoard();
        RefreshTabs();
        if (tabs.SelectedIndex == 1)
            RefreshFooter();
    }

    internal void ShowTab(int index)
    {
        tabs.SelectedIndex = index;
        requestsPage.Visible = index == 0;
        teamsPage.Visible = index == 1;
        RefreshFooter();
        UpdateHint();
        if (index == 1)
            FitBoard();
    }

    private void MarkChanged(int? selectId)
    {
        dirty = true;
        if (teams.Count > 0)
            teamsStale = true;
        RefreshAll(selectId);
    }

    private void Flash(string text)
    {
        footer.Flash = text;
        footer.Invalidate();
        flashTimer.Stop();
        flashTimer.Start();
    }

    /// <summary>Подтверждает выбранную заявку одним щелчком (статус «Подтверждена»).</summary>
    internal void ConfirmSelected()
    {
        Participant? p = SelectedParticipant();
        if (p is null || p.Status == RegistrationStatus.Confirmed)
            return;
        Participant changed = p.Clone();
        changed.Status = RegistrationStatus.Confirmed;
        try
        {
            registry.Update(changed);
            MarkChanged(p.Id);
            Flash(L.T($"✓ заявка № {p.Id:00} подтверждена", $"✓ № {p.Id:00} өтінім расталды"));
        }
        catch (RegistryException ex)
        {
            ShowError(ErrorText(ex));
        }
    }

    /// <summary>Окно справки (утилита снимков показывает его без показа на экране).</summary>
    internal MessageForm CreateHelp() => new(
        L.T("Как пользоваться программой", "Бағдарламаны қалай қолдану керек"),
        L.T("1. «＋ Новая заявка» - участник: ФИО, e-mail, роль и уровень. В блоке «Команда» он выбирает: без команды, " +
            "создать свою (станет капитаном и получит код-приглашение), вступить по коду или отправить запрос капитану.\n" +
            "2. «Запросы» вверху - капитан принимает или отклоняет запросы. Там же коды всех своих команд.\n" +
            "3. Выберите заявку и нажмите «Подтвердить заявку». В команды попадают только подтверждённые.\n" +
            "4. Вкладка «Команды» → «Распределить участников без команды». Свои команды остаются, неполные дополняются " +
            "недостающими ролями, из остальных собираются новые равные команды. «Другой вариант» - распределить заново.\n" +
            "5. «Контакты для капитанов» - кого добавили в их команды, с почтой. «Сохранить состав в файл» - всё в текстовом файле.\n" +
            "Размер команды - кнопка «⚙ В команде до N чел.» (настройки хакатона, хранятся в файле заявок).\n\n" +
            "Клавиши: Ctrl+N - заявка, Ctrl+R - запросы, Enter - изменить, Delete - удалить, Ctrl+F - поиск (и по названию команды), " +
            "Ctrl+1 / Ctrl+2 - вкладки, Ctrl+S - сохранить, Ctrl+O - открыть, Ctrl+L - язык, F1 - справка.",
            "1. «＋ Жаңа өтінім» - қатысушы: аты-жөні, e-mail, рөлі мен деңгейі. «Команда» блогында ол таңдайды: командасыз, " +
            "өз командасын құру (капитан болады, шақыру кодын алады), код арқылы кіру немесе капитанға сұраныс жіберу.\n" +
            "2. Жоғарыдағы «Сұраныстар» - капитан сұраныстарды қабылдайды не қабылдамайды. Сол жерде өз командаларының кодтары.\n" +
            "3. Өтінімді таңдап, «Өтінімді растау» басыңыз. Командаларға тек расталғандар кіреді.\n" +
            "4. «Командалар» қойындысы → «Командасыздарды бөлу». Өз командалары қалады, толық еместері жетпейтін рөлдермен " +
            "толықтырылады, қалғандарынан тең жаңа командалар құрылады. «Басқа нұсқа» - қайта бөлу.\n" +
            "5. «Капитандарға байланыс» - олардың командасына кім қосылды, поштасымен. «Құрамды файлға сақтау» - бәрі мәтіндік файлда.\n" +
            "Команда өлшемі - «⚙ Командада N адамға дейін» батырмасы (хакатон баптаулары, өтінімдер файлында сақталады).\n\n" +
            "Пернелер: Ctrl+N - өтінім, Ctrl+R - сұраныстар, Enter - өзгерту, Delete - жою, Ctrl+F - іздеу (команда атауы бойынша да), " +
            "Ctrl+1 / Ctrl+2 - қойындылар, Ctrl+S - сақтау, Ctrl+O - ашу, Ctrl+L - тіл, F1 - анықтама."),
        Theme.Violet, 760f,
        (L.T("Понятно", "Түсінікті"), DialogResult.OK, ButtonKind.Primary));

    private void ShowHelp()
    {
        using MessageForm help = CreateHelp();
        help.ShowDialog(this);
    }

    // ------------------------------------------------------------------ действия

    /// <summary>Окно новой заявки (утилита снимков открывает его без показа на экране).</summary>
    internal ParticipantForm CreateEditor(Participant? existing)
    {
        Participant draft = existing ?? new Participant
        {
            RegisteredAt = DateTime.Now,
            Role = Role.Backend,
            Level = 2,
            Status = RegistrationStatus.Pending
        };
        return new ParticipantForm(draft, registry, existing is null);
    }

    internal void AddParticipant()
    {
        using ParticipantForm form = CreateEditor(null);
        if (form.ShowDialog(this) == DialogResult.OK)
            AddResult(form.Result, form.TeamChoice);
    }

    /// <summary>Добавляет заявку из окна ввода с выбором команды и выделяет её в таблице.</summary>
    internal void AddResult(Participant participant, TeamChoice? choice = null)
    {
        try
        {
            int id = registry.Add(participant, choice ?? TeamChoice.None);
            MarkChanged(id);
            AfterTeamChoice(id, choice, L.T($"✓ добавлена заявка № {id:00}", $"✓ № {id:00} өтінім қосылды"));
        }
        catch (RegistryException ex)
        {
            ShowError(ErrorText(ex));
        }
    }

    internal void EditSelected()
    {
        Participant? p = SelectedParticipant();
        if (p is null)
            return;
        using ParticipantForm form = CreateEditor(p);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            registry.Update(form.Result, form.TeamChoice);
            MarkChanged(p.Id);
            AfterTeamChoice(p.Id, form.TeamChoice, L.T($"✓ изменена заявка № {p.Id:00}", $"✓ № {p.Id:00} өтінім өзгертілді"));
        }
        catch (RegistryException ex)
        {
            ShowError(ErrorText(ex));
        }
    }

    private static string ErrorText(RegistryException ex)
    {
        List<string> lines = ex.Errors.Select(L.Error).Concat(ex.TeamErrors.Select(L.TeamError)).ToList();
        return lines.Count > 0 ? string.Join("\n", lines) : ex.Message;
    }

    // Сообщение после выбора в блоке «Команда»: код новой команды, вступление или отправленный запрос.
    private void AfterTeamChoice(int id, TeamChoice? choice, string done)
    {
        Participant? p = registry.Find(id);
        string? team = p is null ? null : registry.TeamNameOf(p);
        switch (choice?.Kind)
        {
            case TeamChoiceKind.Create when p?.TeamId is int teamId:
                Flash(L.T($"✓ создана команда «{team}», капитан - заявка № {id:00}", $"✓ «{team}» командасы құрылды, капитан - № {id:00}"));
                if (!ShowInviteDialog)
                    break;
                using (MessageForm message = CreateInviteMessage(registry.FindTeam(teamId)!))
                    if (message.ShowDialog(this) == DialogResult.Retry)
                        Clipboard.SetText(InviteCode.Format(registry.FindTeam(teamId)!.Code));
                break;
            case TeamChoiceKind.JoinByCode:
                Flash(L.T($"✓ заявка № {id:00} вступила в команду «{team}» по коду", $"✓ № {id:00} өтінім код арқылы «{team}» командасына кірді"));
                break;
            case TeamChoiceKind.Request:
                string target = registry.WaitingFor(id)?.Name ?? "";
                Flash(L.T($"✓ заявка № {id:00}: запрос отправлен капитану «{target}»", $"✓ № {id:00}: сұраныс «{target}» капитанына жіберілді"));
                break;
            default:
                Flash(done);
                break;
        }
    }

    /// <summary>Сообщение с кодом-приглашением новой команды (утилита снимков показывает его без показа на экране).</summary>
    internal MessageForm CreateInviteMessage(TeamRecord team) => new(
        L.T($"Команда «{team.Name}» создана", $"«{team.Name}» командасы құрылды"),
        L.T($"Код-приглашение:   {InviteCode.Format(team.Code)}\n\n" +
            "Отправьте код друзьям: в окне заявки они выбирают «Команда» → «Вступить по коду» и сразу попадают в команду.\n" +
            "Кто без кода, отправляет запрос капитану - он приходит в окно «Запросы» (кнопка вверху), капитан принимает или отклоняет.\n" +
            $"Если команда не наберёт {registry.TeamSize} человек, программа дополнит её участниками без команды, а капитан получит их контакты.",
            $"Шақыру коды:   {InviteCode.Format(team.Code)}\n\n" +
            "Кодты достарыңызға жіберіңіз: өтінім терезесінде олар «Команда» → «Код арқылы кіру» таңдайды да, бірден командаға кіреді.\n" +
            "Коды жоқтар капитанға сұраныс жібереді - ол «Сұраныстар» терезесіне келеді (жоғарыдағы батырма), капитан қабылдайды не қабылдамайды.\n" +
            $"Команда {registry.TeamSize} адам жинамаса, бағдарлама оны командасыз қатысушылармен толықтырады, ал капитан олардың байланысын алады."),
        Theme.Green, 640f,
        (L.T("Скопировать код", "Кодты көшіру"), DialogResult.Retry, ButtonKind.Primary),
        (L.T("Готово", "Дайын"), DialogResult.OK, ButtonKind.Outline));

    /// <summary>Окно «Запросы» (утилита снимков открывает его без показа на экране).</summary>
    internal RequestsForm CreateRequests() => new(registry, text =>
    {
        MarkChanged(SelectedId());
        Flash(text);
    });

    internal void ShowRequests()
    {
        using RequestsForm form = CreateRequests();
        form.ShowDialog(this);
    }

    /// <summary>Окно «Настройки хакатона» (утилита снимков открывает его без показа на экране).</summary>
    internal SettingsForm CreateSettings() => new(registry.TeamSize, registry.LargestOwnTeam());

    private void ShowSettings()
    {
        using SettingsForm form = CreateSettings();
        if (form.ShowDialog(this) != DialogResult.OK || form.TeamSize == registry.TeamSize)
            return;
        SetTeamSize(form.TeamSize);
        Flash(L.T($"✓ размер команды: до {registry.TeamSize} человек", $"✓ команда өлшемі: {registry.TeamSize} адамға дейін"));
    }

    /// <summary>Окно с контактами для капитанов (утилита снимков открывает его без показа на экране).</summary>
    internal TextReportForm CreateCaptains() => new(
        L.T("Контакты для капитанов", "Капитандарға байланыс"),
        L.T("Кого программа добавила в свои команды. Текст можно скопировать и отправить капитанам.",
            "Бағдарлама өз командаларына кімді қосты. Мәтінді көшіріп, капитандарға жіберуге болады."),
        CaptainsText());

    private void ShowCaptains()
    {
        if (teamsStale)
            BuildTeams();
        using TextReportForm form = CreateCaptains();
        form.ShowDialog(this);
    }

    /// <summary>Вопрос перед удалением (утилита снимков показывает его без показа на экране).</summary>
    internal MessageForm CreateDeleteQuestion(Participant p) => new(
        L.T("Удалить заявку?", "Өтінімді жою керек пе?"),
        L.T($"Заявка № {p.Id:00} «{p.FullName}» будет удалена из списка. Номер {p.Id:00} больше не будет выдан.",
            $"№ {p.Id:00} «{p.FullName}» өтінімі тізімнен жойылады. {p.Id:00} нөмірі қайта берілмейді.") + CaptainNote(p),
        Theme.Red, 540f,
        (L.T("Удалить", "Жою"), DialogResult.Yes, ButtonKind.Danger),
        (L.T("Отмена", "Бас тарту"), DialogResult.No, ButtonKind.Outline));

    // Удаляется капитан - кто станет новым капитаном или что команда исчезнет.
    private string CaptainNote(Participant p)
    {
        TeamRecord? team = p.TeamId is int id ? registry.FindTeam(id) : null;
        if (team is null || team.CaptainId != p.Id)
            return "";
        Participant? next = registry.MembersOf(team.Id).Where(m => m.Id != p.Id)
            .OrderBy(m => m.Status == RegistrationStatus.Cancelled ? 1 : 0).ThenBy(m => m.Id).FirstOrDefault();
        return next is null
            ? L.T($"\nЭто последний участник команды «{team.Name}» - команда будет удалена.",
                $"\nБұл «{team.Name}» командасының соңғы қатысушысы - команда жойылады.")
            : L.T($"\nЭто капитан команды «{team.Name}». Капитаном станет {next.FullName}.",
                $"\nБұл «{team.Name}» командасының капитаны. Капитан {next.FullName} болады.");
    }

    internal void DeleteSelected()
    {
        Participant? p = SelectedParticipant();
        if (p is null)
            return;
        using MessageForm question = CreateDeleteQuestion(p);
        if (question.ShowDialog(this) != DialogResult.Yes)
            return;
        int index = grid.SelectedRows[0].Index;
        registry.Remove(p.Id);
        int? next = index + 1 < grid.Rows.Count ? ((Participant)grid.Rows[index + 1].Tag!).Id
            : index > 0 ? ((Participant)grid.Rows[index - 1].Tag!).Id : null;
        MarkChanged(next);
        Flash(L.T($"✓ удалена заявка № {p.Id:00}", $"✓ № {p.Id:00} өтінім жойылды"));
    }

    internal bool SaveFile()
    {
        try
        {
            storage.Save(registry);
            dirty = false;
            UpdateTitle();
            Flash(L.T($"✓ сохранено {DateTime.Now:HH:mm}", $"✓ сақталды {DateTime.Now:HH:mm}"));
            return true;
        }
        catch (StorageException ex)
        {
            ShowError(L.T("Файл не сохранён.", "Файл сақталмады.") + "\n" + ex.Message);
            return false;
        }
    }

    private void OpenFile()
    {
        if (!ConfirmDiscard())
            return;
        using var dialog = new OpenFileDialog
        {
            Filter = L.T("Заявки хакатона (*.json)|*.json|Все файлы|*.*", "Хакатон өтінімдері (*.json)|*.json|Барлық файлдар|*.*"),
            InitialDirectory = Path.GetDirectoryName(path)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        var newStorage = new JsonRegistryStorage(dialog.FileName);
        if (LoadData(newStorage, showErrors: true))
        {
            storage = newStorage;
            path = dialog.FileName;
            RefreshAll(null);
            Flash(L.T($"✓ открыт файл, заявок: {registry.Count}", $"✓ файл ашылды, өтінім: {registry.Count}"));
        }
    }

    /// <summary>Загружает реестр; при ошибке сообщает и оставляет прежние данные.</summary>
    private bool LoadData(IRegistryStorage source, bool showErrors)
    {
        try
        {
            registry = source.Load();
            dirty = false;
            teams = [];
            teamsStale = false;
            return true;
        }
        catch (StorageException ex)
        {
            if (showErrors)
                BeginInvokeWhenReady(() => ShowError(L.T("Файл не открыт.", "Файл ашылмады.") + "\n" + ex.Message));
            return false;
        }
    }

    private void BeginInvokeWhenReady(Action action)
    {
        if (IsHandleCreated)
            action();
        else
            Shown += (_, _) => action();
    }

    internal void BuildTeams()
    {
        teams = TeamBuilder.Distribute(registry.All(), registry.Teams(), registry.PendingRequests(), registry.TeamSize, seed);
        builtSize = registry.TeamSize;
        teamsStale = false;
        exported = false;
        RefreshTeamsUi();
        RefreshFooter();
    }

    /// <summary>Текст файла с составом команд.</summary>
    internal string TeamsText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(L.T("Хакатон - состав команд", "Хакатон - командалар құрамы"));
        sb.AppendLine(L.T($"Собрано: {DateTime.Now:dd.MM.yyyy HH:mm}; в команде не больше {builtSize} человек; файл заявок: {Path.GetFileName(path)}",
            $"Құрылды: {DateTime.Now:dd.MM.yyyy HH:mm}; командада {builtSize} адамнан көп емес; өтінімдер файлы: {Path.GetFileName(path)}"));
        sb.AppendLine(L.T("Свои команды собрали участники; «+» - добавлен программой; «*» - капитан.",
            "Өз командаларын қатысушылар құрды; «+» - бағдарлама қосты; «*» - капитан."));
        foreach (Team t in teams)
        {
            sb.AppendLine();
            string kind = t.IsOwn ? L.T($"своя команда, код {InviteCode.Format(t.Code!)}", $"өз командасы, коды {InviteCode.Format(t.Code!)}")
                : L.T("собрала программа", "бағдарлама құрды");
            sb.AppendLine($"{L.TeamTitle(t).ToUpper()}  ({kind}; {L.T("сила", "күші")} {t.TotalLevel}, {L.People(t.Members.Count)})");
            foreach (Participant m in t.Members)
            {
                string mark = m.Id == t.CaptainId ? "*" : t.AddedIds.Contains(m.Id) ? "+" : " ";
                sb.AppendLine($" {mark}{m.Id,3:00}  {m.FullName,-28} {L.Role(m.Role).ToLowerInvariant(),-10} {L.T("уровень", "деңгей")} {m.Level}  {m.Email}");
            }
            if (t.Reserved > 0)
                sb.AppendLine("  " + L.T($"ждут ответа капитана: {t.Reserved}", $"капитан жауабын күтуде: {t.Reserved}"));
            List<Role> missing = t.StillMissing();
            if (missing.Count > 0)
                sb.AppendLine("  " + L.T("нет ролей: ", "рөлдер жоқ: ") + string.Join(", ", missing.Select(r => L.Role(r).ToLowerInvariant())));
        }
        sb.AppendLine();
        sb.Append(CaptainsText());
        return sb.ToString();
    }

    /// <summary>Контакты для капитанов: кого программа добавила в их команды.</summary>
    internal string CaptainsText()
    {
        var sb = new StringBuilder();
        sb.AppendLine(L.T("КОНТАКТЫ ДЛЯ КАПИТАНОВ", "КАПИТАНДАРҒА БАЙЛАНЫС"));
        foreach (Team t in teams.Where(t => t.IsOwn))
        {
            Participant? captain = t.Members.FirstOrDefault(m => m.Id == t.CaptainId);
            sb.AppendLine();
            sb.AppendLine(L.T($"Капитану команды «{t.Name}»: {captain?.FullName}, {captain?.Email}",
                $"«{t.Name}» командасының капитанына: {captain?.FullName}, {captain?.Email}"));
            List<Participant> added = t.Members.Where(m => t.AddedIds.Contains(m.Id)).ToList();
            if (added.Count == 0)
            {
                sb.AppendLine(L.T("  Новых участников программа не добавляла.", "  Бағдарлама жаңа қатысушы қосқан жоқ."));
                continue;
            }
            sb.AppendLine(L.T("  Программа добавила к вам - свяжитесь с ними:", "  Бағдарлама сізге қосты - олармен байланысыңыз:"));
            foreach (Participant m in added)
            {
                string inst = m.Institution.Length > 0 ? m.Institution : L.T("заведение не указано", "оқу орны көрсетілмеген");
                sb.AppendLine($"  - {m.FullName}, {L.Role(m.Role).ToLowerInvariant()}, {L.Level(m.Level)}; {m.Email}; {inst}");
            }
        }
        return sb.ToString();
    }

    private void ExportTeams()
    {
        if (teams.Count == 0)
            return;
        if (teamsStale)
            BuildTeams();
        using var dialog = new SaveFileDialog
        {
            Filter = L.T("Текстовый файл (*.txt)|*.txt", "Мәтіндік файл (*.txt)|*.txt"),
            FileName = L.T("команды.txt", "командалар.txt"),
            InitialDirectory = Path.GetDirectoryName(path)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            File.WriteAllText(dialog.FileName, TeamsText(), new UTF8Encoding(true));
            exported = true;
            RefreshTeamsUi();
            Flash(L.T("✓ состав сохранён: ", "✓ құрам сақталды: ") + Path.GetFileName(dialog.FileName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError(L.T("Файл не сохранён.", "Файл сақталмады.") + "\n" + ex.Message);
        }
    }

    private void ShowError(string text)
    {
        using var box = new MessageForm(L.T("Ошибка", "Қате"), text, Theme.Red, 540f, ("OK", DialogResult.OK, ButtonKind.Outline));
        box.ShowDialog(this);
    }

    /// <summary>Вопрос о несохранённых изменениях; false - пользователь передумал.</summary>
    private bool ConfirmDiscard()
    {
        if (!dirty)
            return true;
        using var question = new MessageForm(
            L.T("Сохранить изменения?", "Өзгерістерді сақтау керек пе?"),
            L.T("В списке заявок есть несохранённые изменения.", "Өтінімдер тізімінде сақталмаған өзгерістер бар."),
            Theme.Orange, 540f,
            (L.T("Сохранить", "Сақтау"), DialogResult.Yes, ButtonKind.Success),
            (L.T("Не сохранять", "Сақтамау"), DialogResult.No, ButtonKind.Outline),
            (L.T("Отмена", "Бас тарту"), DialogResult.Cancel, ButtonKind.Outline));
        DialogResult answer = question.ShowDialog(this);
        return answer == DialogResult.No || (answer == DialogResult.Yes && SaveFile());
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !ConfirmDiscard())
            e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.N: AddParticipant(); return true;
            case Keys.Control | Keys.R: ShowRequests(); return true;
            case Keys.Control | Keys.O: OpenFile(); return true;
            case Keys.Control | Keys.S: SaveFile(); return true;
            case Keys.Control | Keys.F: ShowTab(0); searchBox.Focus(); searchBox.SelectAll(); return true;
            case Keys.Control | Keys.L: SetLanguage(!L.Kz); return true;
            case Keys.Control | Keys.D1: ShowTab(0); return true;
            case Keys.Control | Keys.D2: ShowTab(1); return true;
            case Keys.F1: ShowHelp(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ------------------------------------------------------------------ для утилиты снимков

    internal void SetFilter(Role? role, RegistrationStatus? status, int? level, string text)
    {
        roleFilter = role;
        statusFilter = status;
        levelFilter = level;
        searchBox.Text = text;
        UpdateChips();
        RefreshGrid(SelectedId());
    }

    internal void SelectId(int id) => RefreshGrid(id);

    internal Registry Registry => registry;

    /// <summary>Размер команды из настроек хакатона (окно «Настройки» и утилита снимков).</summary>
    internal void SetTeamSize(int size)
    {
        try
        {
            registry.SetTeamSize(size);
            MarkChanged(SelectedId());
        }
        catch (RegistryException ex)
        {
            ShowError(ErrorText(ex));
        }
    }

    internal IReadOnlyList<Team> Teams => teams;

    /// <summary>false - не показывать окно с кодом после создания команды (утилита снимков снимает его отдельно).</summary>
    internal bool ShowInviteDialog { get; set; } = true;

    /// <summary>«Другой вариант» с заданным зерном случайности.</summary>
    internal void Reshuffle(int newSeed)
    {
        seed = newSeed;
        BuildTeams();
    }
}
