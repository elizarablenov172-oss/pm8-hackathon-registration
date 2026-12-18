using Hackathon.Core;

namespace Hackathon.Tests;

/// <summary>Готовые заявки для тестов.</summary>
internal static class TestData
{
    private static int counter;

    /// <summary>Верная заявка; почта каждый раз новая, чтобы не было повтора.</summary>
    public static Participant Valid(
        Role role = Role.Backend,
        int level = 2,
        RegistrationStatus status = RegistrationStatus.Confirmed,
        string name = "Тестов Тест",
        string institution = "Высший IT-колледж") => new()
    {
        FullName = name,
        Email = $"user{Interlocked.Increment(ref counter)}@example.kz",
        Institution = institution,
        Role = role,
        Level = level,
        Status = status,
        RegisteredAt = new DateTime(2026, 12, 10, 12, 0, 0)
    };

    /// <summary>Реестр из учебного набора data/demo.json (копируется рядом с тестами).</summary>
    public static Registry Demo() =>
        new JsonRegistryStorage(Path.Combine(AppContext.BaseDirectory, "demo", "demo.json")).Load();

    /// <summary>Подтверждённые участники с номерами 1..N - для проверки формирования команд.</summary>
    public static List<Participant> Numbered(params (Role Role, int Level)[] people) =>
        people.Select((p, i) =>
        {
            Participant x = Valid(p.Role, p.Level);
            x.Id = i + 1;
            return x;
        }).ToList();
}
