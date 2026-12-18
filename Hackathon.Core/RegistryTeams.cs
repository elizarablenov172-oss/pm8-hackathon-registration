namespace Hackathon.Core;

/// <summary>
/// Свои команды участников: создание с кодом-приглашением, вступление по коду, запросы капитану,
/// уход из команды и передача роли капитана; настройки хакатона.
/// </summary>
public sealed partial class Registry
{
    private readonly List<TeamRecord> teams = [];
    private readonly List<JoinRequest> requests = [];
    private HackathonSettings settings = new();

    /// <summary>Источник случайности для кодов-приглашений (тесты подставляют свой).</summary>
    public Random CodeRandom { get; set; } = new();

    /// <summary>Реестр из файла: заявки, команды, запросы и настройки.</summary>
    public Registry(IEnumerable<Participant> participants, int lastId, IEnumerable<TeamRecord> ownTeams,
        IEnumerable<JoinRequest> joinRequests, HackathonSettings hackathonSettings) : this(participants, lastId)
    {
        foreach (TeamRecord team in ownTeams)
            teams.Add(team.Clone());
        foreach (JoinRequest request in joinRequests)
            requests.Add(request.Clone());
        settings = hackathonSettings.Clone();
    }

    /// <summary>Настройки хакатона (копия).</summary>
    public HackathonSettings Settings => settings.Clone();

    /// <summary>Сколько человек может быть в команде.</summary>
    public int TeamSize => settings.TeamSize;

    /// <summary>Меняет размер команды из настроек хакатона.</summary>
    public void SetTeamSize(int size)
    {
        if (size < TeamBuilder.MinTeamSize || size > TeamBuilder.MaxTeamSize)
            throw new RegistryException("Неверный размер команды.", teamErrors: [TeamError.SizeOutOfRange]);
        if (size < LargestOwnTeam())
            throw new RegistryException("В своей команде уже больше людей.", teamErrors: [TeamError.SizeBelowTeam]);
        settings.TeamSize = size;
    }

    /// <summary>Сколько людей в самой большой своей команде (меньше этого размер в настройках не сделать).</summary>
    public int LargestOwnTeam() => teams.Count == 0 ? 0 : teams.Max(t => Occupied(t.Id));

    /// <summary>Название своей команды участника; null - без команды.</summary>
    public string? TeamNameOf(Participant participant) =>
        participant.TeamId is int id ? teams.FirstOrDefault(t => t.Id == id)?.Name : null;

    /// <summary>Команда, в которую участник отправил запрос и ждёт ответа; null - запроса нет.</summary>
    public TeamRecord? WaitingFor(int participantId)
    {
        JoinRequest? r = requests.FirstOrDefault(x => x.ParticipantId == participantId && x.Status == RequestStatus.Pending);
        return r is null ? null : teams.FirstOrDefault(t => t.Id == r.TeamId)?.Clone();
    }

    /// <summary>Свои команды в порядке создания (копии).</summary>
    public List<TeamRecord> Teams() => teams.OrderBy(t => t.Id).Select(t => t.Clone()).ToList();

    public TeamRecord? FindTeam(int id) => teams.FirstOrDefault(t => t.Id == id)?.Clone();

    /// <summary>Команда по коду-приглашению; код можно вводить с дефисом и строчными буквами.</summary>
    public TeamRecord? FindTeamByCode(string? code)
    {
        string normalized = InviteCode.Normalize(code);
        return teams.FirstOrDefault(t => t.Code == normalized)?.Clone();
    }

    /// <summary>Участники команды (все статусы), капитан первым, затем по номеру.</summary>
    public List<Participant> MembersOf(int teamId)
    {
        int captain = teams.FirstOrDefault(t => t.Id == teamId)?.CaptainId ?? 0;
        return items.Where(p => p.TeamId == teamId)
                    .OrderBy(p => p.Id == captain ? 0 : 1)
                    .ThenBy(p => p.Id)
                    .Select(p => p.Clone())
                    .ToList();
    }

    /// <summary>Занятые места: участники команды, кроме отменённых заявок.</summary>
    public int Occupied(int teamId) =>
        items.Count(p => p.TeamId == teamId && p.Status != RegistrationStatus.Cancelled);

    public bool IsFull(int teamId) => Occupied(teamId) >= settings.TeamSize;

    /// <summary>Запросы без ответа (все или одной команды), по времени.</summary>
    public List<JoinRequest> PendingRequests(int? teamId = null) =>
        requests.Where(r => r.Status == RequestStatus.Pending && (teamId is null || r.TeamId == teamId))
                .OrderBy(r => r.CreatedAt)
                .ThenBy(r => r.Id)
                .Select(r => r.Clone())
                .ToList();

    /// <summary>Все запросы, в том числе с ответом (для файла).</summary>
    public List<JoinRequest> AllRequests() => requests.OrderBy(r => r.Id).Select(r => r.Clone()).ToList();

    /// <summary>
    /// Проверяет выбор в блоке «Команда» до сохранения заявки.
    /// <paramref name="participantId"/> - номер изменяемой заявки, null - новая заявка.
    /// </summary>
    public List<TeamError> CheckTeamChoice(TeamChoice choice, int? participantId)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var errors = new List<TeamError>();
        int? current = participantId is null ? null : items.FirstOrDefault(p => p.Id == participantId)?.TeamId;
        switch (choice.Kind)
        {
            case TeamChoiceKind.Create:
                string name = (choice.Name ?? "").Trim();
                if (name.Length == 0)
                    errors.Add(TeamError.NameEmpty);
                else if (name.Length > TeamRecord.MaxNameLength)
                    errors.Add(TeamError.NameTooLong);
                else if (teams.Any(t => string.Equals(t.Name, name, StringComparison.CurrentCultureIgnoreCase)))
                    errors.Add(TeamError.NameDuplicate);
                break;
            case TeamChoiceKind.JoinByCode:
                if (InviteCode.Normalize(choice.Code).Length == 0)
                {
                    errors.Add(TeamError.CodeEmpty);
                    break;
                }
                TeamRecord? byCode = teams.FirstOrDefault(t => t.Code == InviteCode.Normalize(choice.Code));
                if (byCode is null)
                    errors.Add(TeamError.CodeNotFound);
                else if (byCode.Id == current)
                    errors.Add(TeamError.AlreadyMember);
                else if (IsFull(byCode.Id))
                    errors.Add(TeamError.TeamFull);
                break;
            case TeamChoiceKind.Request:
                if (choice.TeamId is null)
                    errors.Add(TeamError.TeamNotChosen);
                else if (teams.All(t => t.Id != choice.TeamId))
                    errors.Add(TeamError.TeamNotFound);
                else if (choice.TeamId == current)
                    errors.Add(TeamError.AlreadyMember);
                else if (IsFull(choice.TeamId.Value))
                    errors.Add(TeamError.TeamFull);
                break;
        }
        return errors;
    }

    /// <summary>Капитан принимает запрос: участник вступает в команду, его другие запросы снимаются.</summary>
    public void AcceptRequest(int requestId)
    {
        JoinRequest request = PendingRequest(requestId);
        if (teams.All(t => t.Id != request.TeamId))
            throw new RegistryException("Команда не найдена.", teamErrors: [TeamError.TeamNotFound]);
        if (IsFull(request.TeamId))
            throw new RegistryException("Команда заполнена.", teamErrors: [TeamError.TeamFull]);
        Participant p = items.First(x => x.Id == request.ParticipantId);
        LeaveTeam(p);
        p.TeamId = request.TeamId;
        request.Status = RequestStatus.Accepted;
        DropPendingRequests(p.Id);
    }

    /// <summary>Капитан отклоняет запрос: участник остаётся без команды (его распределит программа).</summary>
    public void DeclineRequest(int requestId) => PendingRequest(requestId).Status = RequestStatus.Declined;

    // Выбор уже проверен CheckTeamChoice.
    private void ApplyTeamChoice(Participant p, TeamChoice choice)
    {
        switch (choice.Kind)
        {
            case TeamChoiceKind.None:
                LeaveTeam(p);
                DropPendingRequests(p.Id);
                break;
            case TeamChoiceKind.Create:
                LeaveTeam(p);
                DropPendingRequests(p.Id);
                var team = new TeamRecord
                {
                    Id = teams.Count == 0 ? 1 : teams.Max(t => t.Id) + 1,
                    Name = choice.Name!.Trim(),
                    Code = NewCode(),
                    CaptainId = p.Id,
                    CreatedAt = p.RegisteredAt == default ? DateTime.Now : p.RegisteredAt
                };
                teams.Add(team);
                p.TeamId = team.Id;
                break;
            case TeamChoiceKind.JoinByCode:
                TeamRecord target = teams.First(t => t.Code == InviteCode.Normalize(choice.Code));
                LeaveTeam(p);
                DropPendingRequests(p.Id);
                p.TeamId = target.Id;
                break;
            case TeamChoiceKind.Request:
                // Пока капитан не ответил, участник остаётся в прежнем положении; запрос - только один.
                DropPendingRequests(p.Id);
                requests.Add(new JoinRequest
                {
                    Id = requests.Count == 0 ? 1 : requests.Max(r => r.Id) + 1,
                    ParticipantId = p.Id,
                    TeamId = choice.TeamId!.Value,
                    CreatedAt = p.RegisteredAt == default ? DateTime.Now : p.RegisteredAt
                });
                break;
        }
    }

    // Уход из команды. Если уходит капитан, капитаном становится участник с меньшим номером;
    // если в команде никого не осталось, команда и запросы в неё удаляются.
    private void LeaveTeam(Participant p)
    {
        if (p.TeamId is not int teamId)
            return;
        p.TeamId = null;
        TeamRecord? team = teams.FirstOrDefault(t => t.Id == teamId);
        if (team is null || team.CaptainId != p.Id)
            return;
        Participant? next = items.Where(x => x.TeamId == teamId)
                                 .OrderBy(x => x.Status == RegistrationStatus.Cancelled ? 1 : 0)
                                 .ThenBy(x => x.Id)
                                 .FirstOrDefault();
        if (next is not null)
        {
            team.CaptainId = next.Id;
            return;
        }
        teams.Remove(team);
        requests.RemoveAll(r => r.TeamId == teamId);
    }

    private void DropPendingRequests(int participantId) =>
        requests.RemoveAll(r => r.ParticipantId == participantId && r.Status == RequestStatus.Pending);

    private JoinRequest PendingRequest(int requestId) =>
        requests.FirstOrDefault(r => r.Id == requestId && r.Status == RequestStatus.Pending)
        ?? throw new RegistryException("Запрос не найден.", teamErrors: [TeamError.RequestNotFound]);

    private string NewCode()
    {
        string code;
        do
            code = InviteCode.Create(CodeRandom);
        while (teams.Any(t => t.Code == code));
        return code;
    }
}
