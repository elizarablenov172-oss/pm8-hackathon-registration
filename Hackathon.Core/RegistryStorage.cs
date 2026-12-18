using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Hackathon.Core;

/// <summary>Файл не удалось прочитать или записать.</summary>
public sealed class StorageException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Хранилище реестра. Интерфейс позволяет подменить файл в тестах.</summary>
public interface IRegistryStorage
{
    Registry Load();

    void Save(Registry registry);
}

/// <summary>Реестр в файле JSON: {"lastId": N, "settings": {...}, "participants": [...], "teams": [...], "requests": [...]}.
/// Файл прежней версии (без команд и настроек) тоже читается.</summary>
public sealed class JsonRegistryStorage(string path) : IRegistryStorage
{
    private sealed class FileModel
    {
        public int LastId { get; set; }
        public HackathonSettings? Settings { get; set; } = new();
        public List<Participant> Participants { get; set; } = [];
        public List<TeamRecord>? Teams { get; set; } = [];
        public List<JoinRequest>? Requests { get; set; } = [];
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Кириллица и казахские буквы - как есть, а не А.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter() }
    };

    public string Path { get; } = path;

    /// <summary>Загружает реестр; файла нет - пустой реестр. Повреждённый файл - <see cref="StorageException"/>.</summary>
    public Registry Load()
    {
        if (!File.Exists(Path))
            return new Registry();
        try
        {
            string json = File.ReadAllText(Path);
            FileModel model = JsonSerializer.Deserialize<FileModel>(json, Options)
                              ?? throw new StorageException("Файл пуст.");
            if (model.Participants.Select(p => p.Id).Distinct().Count() != model.Participants.Count)
                throw new StorageException("В файле повторяются номера заявок.");
            List<TeamRecord> teams = model.Teams ?? [];
            List<JoinRequest> requests = model.Requests ?? [];
            HackathonSettings settings = model.Settings ?? new HackathonSettings();
            CheckLinks(model.Participants, teams, requests, settings);
            return new Registry(model.Participants, model.LastId, teams, requests, settings);
        }
        catch (JsonException ex)
        {
            throw new StorageException($"Файл повреждён: {ex.Message}", ex);
        }
        catch (IOException ex)
        {
            throw new StorageException($"Файл не прочитан: {ex.Message}", ex);
        }
    }

    /// <summary>Сохраняет через временный файл, чтобы сбой записи не испортил прежний файл.</summary>
    public void Save(Registry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var model = new FileModel
        {
            LastId = registry.LastId,
            Settings = registry.Settings,
            Participants = registry.All(),
            Teams = registry.Teams(),
            Requests = registry.AllRequests()
        };
        string temp = Path + ".tmp";
        try
        {
            string? dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path));
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(temp, JsonSerializer.Serialize(model, Options));
            File.Move(temp, Path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Файл не сохранён: {ex.Message}", ex);
        }
    }

    // Ссылки между записями должны сходиться, иначе файл испорчен.
    private static void CheckLinks(List<Participant> participants, List<TeamRecord> teams,
        List<JoinRequest> requests, HackathonSettings settings)
    {
        if (settings.TeamSize < TeamBuilder.MinTeamSize || settings.TeamSize > TeamBuilder.MaxTeamSize)
            throw new StorageException("В настройках неверный размер команды.");
        if (teams.Select(t => t.Id).Distinct().Count() != teams.Count ||
            teams.Select(t => t.Code).Distinct().Count() != teams.Count)
            throw new StorageException("В файле повторяются номера или коды команд.");
        var teamIds = teams.Select(t => t.Id).ToHashSet();
        if (participants.Any(p => p.TeamId is int id && !teamIds.Contains(id)))
            throw new StorageException("Заявка ссылается на несуществующую команду.");
        if (teams.Any(t => !participants.Any(p => p.Id == t.CaptainId && p.TeamId == t.Id)))
            throw new StorageException("Капитан команды не состоит в ней.");
        var ids = participants.Select(p => p.Id).ToHashSet();
        if (requests.Any(r => !ids.Contains(r.ParticipantId) || !teamIds.Contains(r.TeamId)))
            throw new StorageException("Запрос ссылается на несуществующую заявку или команду.");
    }
}
