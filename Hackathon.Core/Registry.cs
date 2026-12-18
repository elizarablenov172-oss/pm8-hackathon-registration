namespace Hackathon.Core;

/// <summary>Условия отбора заявок; пустое поле (null или "") - без ограничения.</summary>
public sealed record ParticipantFilter(
    Role? Role = null,
    int? Level = null,
    RegistrationStatus? Status = null,
    string? Text = null);

/// <summary>Ошибка операции с реестром: заявка не прошла проверку или не найдена.</summary>
public sealed class RegistryException : Exception
{
    public IReadOnlyList<ValidationError> Errors { get; }

    /// <summary>Ошибки блока «Команда» и ответов на запросы.</summary>
    public IReadOnlyList<TeamError> TeamErrors { get; }

    public RegistryException(string message, IReadOnlyList<ValidationError>? errors = null,
        IReadOnlyList<TeamError>? teamErrors = null) : base(message)
    {
        Errors = errors ?? [];
        TeamErrors = teamErrors ?? [];
    }
}

/// <summary>Реестр заявок хакатона: хранение в списке, добавление, изменение, удаление, поиск и отбор.
/// Свои команды, запросы и настройки - в RegistryTeams.cs.</summary>
public sealed partial class Registry
{
    private readonly List<Participant> items = [];

    /// <summary>Последний выданный номер. Номера удалённых заявок повторно не выдаются.</summary>
    public int LastId { get; private set; }

    public int Count => items.Count;

    public Registry()
    {
    }

    /// <summary>Реестр из загруженных записей (файл); номера сохраняются как есть.</summary>
    public Registry(IEnumerable<Participant> participants, int lastId)
    {
        foreach (Participant participant in participants)
            items.Add(participant.Clone());
        LastId = Math.Max(lastId, items.Count == 0 ? 0 : items.Max(p => p.Id));
    }

    /// <summary>Все заявки в порядке номеров (копии).</summary>
    public List<Participant> All() => items.OrderBy(p => p.Id).Select(p => p.Clone()).ToList();

    /// <summary>Добавляет заявку без команды и возвращает выданный ей номер.</summary>
    public int Add(Participant participant) => Add(participant, TeamChoice.None);

    /// <summary>Добавляет заявку и выполняет выбор в блоке «Команда»; возвращает выданный номер.
    /// Если заявка или выбор команды неверны, ничего не меняется.</summary>
    public int Add(Participant participant, TeamChoice choice)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(choice);
        Participant copy = participant.Clone();
        copy.Id = LastId + 1;
        copy.TeamId = null;
        Normalize(copy);
        List<ValidationError> errors = ParticipantValidator.Validate(copy, items);
        List<TeamError> teamErrors = CheckTeamChoice(choice, null);
        if (errors.Count > 0 || teamErrors.Count > 0)
            throw new RegistryException("Заявка не прошла проверку.", errors, teamErrors);
        items.Add(copy);
        LastId = copy.Id;
        ApplyTeamChoice(copy, choice);
        return copy.Id;
    }

    /// <summary>Заменяет заявку с тем же номером; команда не меняется.</summary>
    public void Update(Participant participant) => Update(participant, TeamChoice.Keep);

    /// <summary>Заменяет заявку с тем же номером и выполняет выбор в блоке «Команда».</summary>
    public void Update(Participant participant, TeamChoice choice)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(choice);
        int index = items.FindIndex(p => p.Id == participant.Id);
        if (index < 0)
            throw new RegistryException($"Заявка № {participant.Id} не найдена.");
        Participant copy = participant.Clone();
        copy.TeamId = items[index].TeamId;      // команда меняется только через выбор в блоке «Команда»
        Normalize(copy);
        List<ValidationError> errors = ParticipantValidator.Validate(copy, items);
        List<TeamError> teamErrors = CheckTeamChoice(choice, copy.Id);
        if (errors.Count > 0 || teamErrors.Count > 0)
            throw new RegistryException("Заявка не прошла проверку.", errors, teamErrors);
        items[index] = copy;
        ApplyTeamChoice(copy, choice);
    }

    /// <summary>Удаляет заявку, её запросы и членство в команде; false, если такого номера нет.</summary>
    public bool Remove(int id)
    {
        Participant? p = items.FirstOrDefault(x => x.Id == id);
        if (p is null)
            return false;
        LeaveTeam(p);
        requests.RemoveAll(r => r.ParticipantId == id);
        items.Remove(p);
        return true;
    }

    /// <summary>Поиск по номеру; null - не найдено.</summary>
    public Participant? Find(int id) => items.FirstOrDefault(p => p.Id == id)?.Clone();

    /// <summary>Отбор по роли, уровню, статусу и фрагменту ФИО / e-mail / заведения / названия команды (без учёта регистра).</summary>
    public List<Participant> Filter(ParticipantFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        string text = filter.Text?.Trim() ?? "";
        return items
            .Where(p => filter.Role is null || p.Role == filter.Role)
            .Where(p => filter.Level is null || p.Level == filter.Level)
            .Where(p => filter.Status is null || p.Status == filter.Status)
            .Where(p => text.Length == 0 ||
                        p.FullName.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                        p.Email.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                        p.Institution.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
                        (TeamNameOf(p)?.Contains(text, StringComparison.CurrentCultureIgnoreCase) ?? false))
            .OrderBy(p => p.Id)
            .Select(p => p.Clone())
            .ToList();
    }

    /// <summary>Сколько заявок в каждом статусе (все статусы, в том числе с нулём).</summary>
    public Dictionary<RegistrationStatus, int> CountByStatus() =>
        Enum.GetValues<RegistrationStatus>().ToDictionary(s => s, s => items.Count(p => p.Status == s));

    /// <summary>Сколько подтверждённых участников в каждой роли.</summary>
    public Dictionary<Role, int> ConfirmedByRole() =>
        Enum.GetValues<Role>().ToDictionary(
            r => r, r => items.Count(p => p.Role == r && p.Status == RegistrationStatus.Confirmed));

    /// <summary>Названия учебных заведений без повторов (для подсказки при вводе).</summary>
    public List<string> Institutions() =>
        items.Select(p => p.Institution.Trim())
             .Where(s => s.Length > 0)
             .Distinct(StringComparer.CurrentCultureIgnoreCase)
             .OrderBy(s => s, StringComparer.CurrentCulture)
             .ToList();

    private static void Normalize(Participant participant)
    {
        participant.FullName = participant.FullName.Trim();
        participant.Email = participant.Email.Trim();
        participant.Institution = participant.Institution.Trim();
    }
}
