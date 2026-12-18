namespace Hackathon.App;

/// <summary>Точка входа программы «Регистрация на хакатон и автоматическое формирование команд».</summary>
internal static class Program
{
    /// <summary>Файл заявок по умолчанию - рядом с программой.</summary>
    private const string DefaultFileName = "participants.json";

    /// <summary>
    /// Аргументы: [путь к файлу заявок] [--kz]. Без пути - participants.json в папке программы;
    /// --kz - интерфейс на казахском (переключается и в окне).
    /// </summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        bool kz = args.Any(a => a.Equals("--kz", StringComparison.OrdinalIgnoreCase));
        string? file = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        string path = file ?? Path.Combine(AppContext.BaseDirectory, DefaultFileName);
        Application.Run(new MainForm(path, kz));
    }
}
