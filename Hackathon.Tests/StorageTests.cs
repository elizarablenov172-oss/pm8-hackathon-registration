using Hackathon.Core;

namespace Hackathon.Tests;

public sealed class StorageTests : IDisposable
{
    // Папка с русскими и казахскими буквами - как реальная папка отчёта.
    private readonly string dir = Path.Combine(Path.GetTempPath(), "хакатон_тест_" + Guid.NewGuid().ToString("N"));

    public StorageTests() => Directory.CreateDirectory(dir);

    public void Dispose() => Directory.Delete(dir, recursive: true);

    private string FilePath(string name = "қатысушылар.json") => Path.Combine(dir, name);

    [Fact(DisplayName = "Ф-01 Сохранение и загрузка: всё совпадает, номер счётчика тоже")]
    public void SaveLoadRoundTrip()
    {
        var r = new Registry();
        r.Add(TestData.Valid(name: "Әбдіхалық Ерлан", role: Role.Design, level: 3));
        int removed = r.Add(TestData.Valid());
        r.Remove(removed);
        var storage = new JsonRegistryStorage(FilePath());
        storage.Save(r);

        Registry loaded = storage.Load();
        Assert.Equal(1, loaded.Count);
        Assert.Equal(2, loaded.LastId);
        Participant p = loaded.Find(1)!;
        Assert.Equal("Әбдіхалық Ерлан", p.FullName);
        Assert.Equal(Role.Design, p.Role);
        Assert.Equal(3, p.Level);
    }

    [Fact(DisplayName = "Ф-02 Казахские буквы в файле записаны как есть, роль и статус - словами")]
    public void ReadableJson()
    {
        var r = new Registry();
        r.Add(TestData.Valid(name: "Нұрғалиева Томирис"));
        new JsonRegistryStorage(FilePath()).Save(r);
        string text = File.ReadAllText(FilePath());
        Assert.Contains("Нұрғалиева Томирис", text);
        Assert.Contains("\"Backend\"", text);
        Assert.Contains("\"Confirmed\"", text);
    }

    [Fact(DisplayName = "Ф-03 Файла нет - пустой реестр")]
    public void MissingFile() =>
        Assert.Equal(0, new JsonRegistryStorage(FilePath("нет.json")).Load().Count);

    [Theory(DisplayName = "Ф-04 Повреждённый файл - понятная ошибка")]
    [InlineData("{ это не json")]
    [InlineData("null")]
    [InlineData("{\"lastId\":2,\"participants\":[{\"id\":1},{\"id\":1}]}")]
    public void CorruptFile(string content)
    {
        File.WriteAllText(FilePath(), content);
        Assert.Throws<StorageException>(() => new JsonRegistryStorage(FilePath()).Load());
    }

    [Fact(DisplayName = "Ф-05 После сохранения не остаётся временного файла")]
    public void NoTempLeft()
    {
        new JsonRegistryStorage(FilePath()).Save(new Registry());
        Assert.Single(Directory.GetFiles(dir));
    }

    [Fact(DisplayName = "Ф-06 Счётчик из файла меньше номеров - берётся наибольший номер")]
    public void LastIdRepaired()
    {
        File.WriteAllText(FilePath(),
            "{\"lastId\":1,\"participants\":[{\"id\":7,\"fullName\":\"А Б\",\"email\":\"a@b.kz\"," +
            "\"level\":1,\"registeredAt\":\"2026-12-01T10:00:00\"}]}");
        Registry r = new JsonRegistryStorage(FilePath()).Load();
        Assert.Equal(7, r.LastId);
        Assert.Equal(8, r.Add(TestData.Valid()));
    }
}
