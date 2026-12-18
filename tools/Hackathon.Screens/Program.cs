using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using Hackathon.App;
using Hackathon.Core;

namespace Hackathon.Screens;

/// <summary>
/// Вспомогательная утилита для отчёта (в программу не входит): открывает настоящие окна программы
/// за пределами экрана на копии учебных данных и снимает их функцией PrintWindow.
/// На снимки не попадает ничего с рабочего стола. Приём взят из утилиты снимков другого студента.
/// Запуск: Hackathon.Screens.exe папка_для_снимков путь_к_demo.json
/// </summary>
internal static class Program
{
    private static readonly Point OffScreen = new(-6000, 100);
    private static string outDir = "";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Использование: Hackathon.Screens <папка для снимков> <demo.json>");
            return 1;
        }

        Console.OutputEncoding = Encoding.UTF8;
        outDir = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(outDir);
        string work = Path.Combine(Path.GetTempPath(), "HackathonShots");
        Directory.CreateDirectory(work);
        string data = Path.Combine(work, "participants.json");
        File.Copy(args[1], data, overwrite: true);

        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var main = new MainForm(data, kz: false) { StartPosition = FormStartPosition.Manual, Location = OffScreen };
        main.Show();
        Pump(1200);

        main.Registry.CodeRandom = new Random(7);      // коды новых команд на снимках каждый раз одинаковые
        main.ShowInviteDialog = false;

        // Вкладка «Заявки»
        main.SelectId(3);
        Shot(main, "01_заявки");
        main.SetLanguage(true);
        Shot(main, "02_заявки_kz");
        main.SetLanguage(false);
        main.SetFilter(Role.Backend, RegistrationStatus.Confirmed, null, "");
        Shot(main, "03_фильтр_роль_статус");
        main.SetFilter(null, null, null, "QazCode");
        Shot(main, "04_поиск_по_команде");
        main.SetFilter(null, null, null, "Шекспир");
        Shot(main, "05_нет_совпадений");
        main.SetFilter(null, null, null, "");

        // Окно новой заявки: без команды, с ошибками, и четыре варианта блока «Команда»
        using (ParticipantForm form = Editor(main))
        {
            Fill(form, "Тұрсынбек Әлішер", "alisher.t@example.kz", Role.Design);
            Shot(form, "06_новая_заявка");
        }
        main.SetLanguage(true);
        using (ParticipantForm form = Editor(main))
        {
            form.NameBox.Text = "Толғанай";
            form.EmailBox.Text = "erasyl.n@example.kz";
            form.InstitutionBox.Text = "";
            form.DatePicker.Value = new DateTime(2026, 12, 20, 15, 40, 0);
            form.Choose(Role.Frontend, 1, RegistrationStatus.Pending);
            form.TouchAll();
            Shot(form, "07_ошибки_ввода_kz");
        }
        main.SetLanguage(false);
        using (ParticipantForm form = Editor(main))
        {
            Fill(form, "Тұрсынбек Әлішер", "alisher.t@example.kz", Role.Design);
            form.ChooseTeam(TeamChoiceKind.Create, "Жұлдыз");
            Shot(form, "08_заявка_своя_команда");
        }
        using (ParticipantForm form = Editor(main))
        {
            Fill(form, "Ахметова Дина", "dina.a@example.kz", Role.Analytics);
            form.ChooseTeam(TeamChoiceKind.JoinByCode, "btr-7k2");
            Shot(form, "09_заявка_по_коду");
        }
        using (ParticipantForm form = Editor(main))
        {
            Fill(form, "Ахметова Дина", "dina.a@example.kz", Role.Analytics);
            form.ChooseTeam(TeamChoiceKind.JoinByCode, "ABC-123");
            form.TouchAll();
            Shot(form, "10_заявка_неверный_код");
        }
        using (ParticipantForm form = Editor(main))
        {
            Fill(form, "Ахметова Дина", "dina.a@example.kz", Role.Analytics);
            form.ChooseTeam(TeamChoiceKind.Request, teamId: 3);
            Shot(form, "11_заявка_запрос_капитану");
        }

        // Создание команды: сообщение с кодом-приглашением
        main.AddResult(Person("Тұрсынбек Әлішер", "alisher.t@example.kz", Role.Design), new TeamChoice(TeamChoiceKind.Create, Name: "Жұлдыз"));
        TeamRecord star = main.Registry.Teams().Last();
        using (Bitmap back = Capture(main))
        using (MessageForm message = main.CreateInviteMessage(star))
            Composite(main, back, message, "12_команда_создана");
        main.AddResult(Person("Ахметова Дина", "dina.a@example.kz", Role.Analytics), new TeamChoice(TeamChoiceKind.Request, TeamId: star.Id));
        Pump(300);
        Shot(main, "13_запрос_отправлен");

        // Окно «Запросы»: три запроса, затем ответы капитанов
        using (RequestsForm requests = Show(main, main.CreateRequests()))
        {
            Shot(requests, "14_запросы");
            requests.Answer(1, accept: true);
            Shot(requests, "15_запрос_принят");
            requests.Answer(3, accept: true);
        }
        using (Bitmap back = Capture(main))
        using (SettingsForm settings = main.CreateSettings())
            Composite(main, back, settings, "16_настройки_хакатона");

        // Вкладка «Команды»
        main.ShowTab(1);
        Shot(main, "17_команды_до_распределения");
        main.BuildTeams();
        Shot(main, "18_команды");
        File.WriteAllText(Path.Combine(outDir, "команды_пример.txt"), main.TeamsText(), new UTF8Encoding(true));
        main.SetLanguage(true);
        Shot(main, "19_команды_kz");
        main.SetLanguage(false);
        using (TextReportForm captains = Show(main, main.CreateCaptains()))
            Shot(captains, "20_контакты_капитанам");
        main.Reshuffle(2);
        Shot(main, "21_другой_вариант");
        main.Reshuffle(1);
        main.SetTeamSize(5);
        Shot(main, "22_размер_изменён");
        main.BuildTeams();
        Shot(main, "23_команды_по_5");
        main.SetTeamSize(4);
        main.BuildTeams();

        // Добавление без команды и вопрос перед удалением капитана
        main.ShowTab(0);
        main.AddResult(Person("Қайратұлы Санжар", "sanzhar.k@example.kz", Role.Frontend), TeamChoice.None);
        Pump(300);
        Shot(main, "24_заявка_добавлена");
        main.ShowTab(1);
        Shot(main, "25_команды_устарели");
        main.ShowTab(0);
        main.SelectId(1);
        using (Bitmap back = Capture(main))
        using (MessageForm question = main.CreateDeleteQuestion(main.Registry.Find(1)!))
            Composite(main, back, question, "26_вопрос_удаления_капитана");

        // Подтверждение ждущей заявки одной кнопкой и окно справки
        main.SelectId(7);
        Shot(main, "27_заявка_ждёт");
        main.ConfirmSelected();
        Shot(main, "28_заявка_подтверждена");
        using (Bitmap back = Capture(main))
        using (MessageForm help = main.CreateHelp())
            Composite(main, back, help, "29_справка");

        // Окно изменения заявки капитана (для инструкции пользователя)
        using (ParticipantForm form = Show(main, main.CreateEditor(main.Registry.Find(22))))
            Shot(form, "30_изменение_заявки_капитана");

        main.Hide();
        main.Dispose();
        Console.WriteLine("Готово: " + outDir);
        return 0;
    }

    private static ParticipantForm Editor(MainForm main) => Show(main, main.CreateEditor(null));

    /// <summary>Показывает окно за пределами экрана.</summary>
    private static T Show<T>(MainForm main, T form) where T : Form
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = OffScreen;
        form.Show(main);
        Pump(500);
        return form;
    }

    /// <summary>Снимок главного окна с сообщением поверх (сообщение тоже вне экрана).</summary>
    private static void Composite(MainForm main, Bitmap back, Form box, string name)
    {
        Show(main, box);
        using Bitmap image = Capture(box);
        SaveComposite(back, image, name);
        box.Close();
    }

    private static void Fill(ParticipantForm form, string name, string email, Role role)
    {
        form.NameBox.Text = name;
        form.EmailBox.Text = email;
        form.InstitutionBox.Text = "Высший IT-колледж";
        form.DatePicker.Value = new DateTime(2026, 12, 20, 15, 40, 0);
        form.Choose(role, 2, RegistrationStatus.Confirmed);
    }

    private static Participant Person(string name, string email, Role role) => new()
    {
        FullName = name,
        Email = email,
        Institution = "Высший IT-колледж",
        Role = role,
        Level = 2,
        Status = RegistrationStatus.Confirmed,
        RegisteredAt = new DateTime(2026, 12, 20, 15, 40, 0)
    };

    private static void Pump(int milliseconds)
    {
        DateTime end = DateTime.Now.AddMilliseconds(milliseconds);
        while (DateTime.Now < end)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }

    private static void Shot(Form form, string name)
    {
        Pump(300);
        form.Refresh();
        Pump(200);
        using Bitmap image = Capture(form);
        Save(image, name);
    }

    private static void Save(Bitmap image, string name)
    {
        image.Save(Path.Combine(outDir, name + ".png"), ImageFormat.Png);
        Console.WriteLine($"{name}.png  {image.Width}x{image.Height}");
        if (Environment.GetEnvironmentVariable("SHOTS_DEBUG") == "1") foreach (Form f in Application.OpenForms) Console.WriteLine($"   {f.Name} {f.GetType().Name} {f.WindowState} {f.Bounds} vis={f.Visible}");
    }

    /// <summary>Накладывает снимок сообщения по центру снимка главного окна.</summary>
    private static void SaveComposite(Bitmap owner, Bitmap box, string name)
    {
        using var result = new Bitmap(owner);
        using (Graphics g = Graphics.FromImage(result))
        {
            using var dim = new SolidBrush(Color.FromArgb(70, 0, 0, 0));
            g.FillRectangle(dim, 0, 0, result.Width, result.Height);
            g.DrawImage(box, (owner.Width - box.Width) / 2, (owner.Height - box.Height) / 2, box.Width, box.Height);
        }
        Save(result, name);
    }

    /// <summary>Снимок окна функцией PrintWindow без невидимой рамки-тени Windows 11.</summary>
    private static Bitmap Capture(Form form)
    {
        IntPtr hwnd = form.Handle;
        Native.GetWindowRect(hwnd, out Native.RECT rect);
        var full = new Bitmap(rect.Right - rect.Left, rect.Bottom - rect.Top, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(full))
        {
            IntPtr hdc = g.GetHdc();
            Native.PrintWindow(hwnd, hdc, Native.PW_RENDERFULLCONTENT);
            g.ReleaseHdc(hdc);
        }
        if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT frame,
                Marshal.SizeOf<Native.RECT>()) != 0)
            return full;
        var crop = new Rectangle(frame.Left - rect.Left, frame.Top - rect.Top, frame.Right - frame.Left, frame.Bottom - frame.Top);
        Bitmap cropped = full.Clone(crop, PixelFormat.Format24bppRgb);
        full.Dispose();
        return cropped;
    }
}

internal static class Native
{
    public const uint PW_RENDERFULLCONTENT = 2;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);
}
