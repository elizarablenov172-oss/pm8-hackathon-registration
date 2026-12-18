namespace Hackathon.Core;

/// <summary>Команда в результате распределения: своя (собрана участниками) или собранная программой.</summary>
public sealed class Team
{
    /// <summary>Порядковый номер на экране и в файле: сначала свои команды, затем собранные программой.</summary>
    public int Number { get; init; }

    /// <summary>Название своей команды; null - команду собрала программа.</summary>
    public string? Name { get; init; }

    /// <summary>Номер записи своей команды в реестре; null - команду собрала программа.</summary>
    public int? OwnId { get; init; }

    public int? CaptainId { get; init; }

    public string? Code { get; init; }

    public bool IsOwn => OwnId is not null;

    public List<Participant> Members { get; } = [];

    /// <summary>Кого программа добавила в свою команду - капитану нужны их контакты.</summary>
    public HashSet<int> AddedIds { get; } = [];

    /// <summary>Роли, которых нет и которые не ждут ответа капитана (для подписи «Нет: …»).</summary>
    public List<Role> StillMissing() => MissingRoles().Except(ReservedRoles).ToList();

    /// <summary>Роли участников, которые ждут ответа капитана; их места заняты.</summary>
    public List<Role> ReservedRoles { get; } = [];

    /// <summary>Места, занятые участниками, которые ждут ответа капитана.</summary>
    public int Reserved => ReservedRoles.Count;

    /// <summary>Сила команды - сумма уровней участников.</summary>
    public int TotalLevel => Members.Sum(m => m.Level);

    /// <summary>Роли, которых в команде нет.</summary>
    public List<Role> MissingRoles() =>
        Enum.GetValues<Role>().Where(r => Members.All(m => m.Role != r)).ToList();
}

/// <summary>
/// Автоматическое формирование команд из подтверждённых участников.
/// Шаг 1: в каждую команду по одному участнику каждой роли; первой раздаётся самая редкая роль,
///        сильные участники - в команду с наименьшей суммой уровней.
/// Шаг 2: остальные участники по убыванию уровня - в самую слабую команду, где есть место.
/// Шаг 3: обмен участниками между командами, пока он закрывает недостающие роли или выравнивает силы.
/// </summary>
public static class TeamBuilder
{
    public const int MinTeamSize = 2;
    public const int MaxTeamSize = 6;
    public const int DefaultTeamSize = 4;

    /// <summary>Число команд: участники делятся на команды не больше <paramref name="teamSize"/> человек.</summary>
    public static int TeamCount(int participantCount, int teamSize)
    {
        CheckSize(teamSize);
        if (participantCount < 0)
            throw new ArgumentOutOfRangeException(nameof(participantCount));
        return (participantCount + teamSize - 1) / teamSize;
    }

    /// <summary>Собирает команды; заявки «на рассмотрении» и «отменена» не участвуют.
    /// <paramref name="random"/> - случайный выбор среди равных по уровню (null - по номеру заявки);
    /// <paramref name="firstNumber"/> - номер первой команды.</summary>
    public static List<Team> Build(IEnumerable<Participant> participants, int teamSize,
        Random? random = null, int firstNumber = 1)
    {
        ArgumentNullException.ThrowIfNull(participants);
        CheckSize(teamSize);

        List<Participant> confirmed = participants.Where(p => p.Status == RegistrationStatus.Confirmed).ToList();
        Dictionary<int, int> tieBreak = confirmed.ToDictionary(p => p.Id, p => random?.Next() ?? p.Id);
        // Сильные первыми; при равном уровне - по номеру заявки или случайно.
        List<Participant> pool = confirmed
            .OrderByDescending(p => p.Level)
            .ThenBy(p => tieBreak[p.Id])
            .ThenBy(p => p.Id)
            .Select(p => p.Clone())
            .ToList();

        int count = TeamCount(pool.Count, teamSize);
        List<Team> teams = Enumerable.Range(firstNumber, count).Select(n => new Team { Number = n }).ToList();
        if (count == 0)
            return teams;

        // Размеры команд отличаются не больше чем на 1: 14 человек по 4 -> 4, 4, 3, 3.
        int[] capacity = new int[count];
        for (int i = 0; i < count; i++)
            capacity[i] = pool.Count / count + (i < pool.Count % count ? 1 : 0);

        // Шаг 1 - роли, начиная с самой редкой: иначе в маленькой команде место займут
        // частые роли, а редкой не хватит места.
        IEnumerable<Role> rolesByRarity = Enum.GetValues<Role>()
            .OrderBy(r => pool.Count(p => p.Role == r))
            .ThenBy(r => r);
        foreach (Role role in rolesByRarity)
        {
            foreach (Participant p in pool.Where(p => p.Role == role).ToList())
            {
                Team? target = Weakest(teams, capacity, firstNumber, t => t.Members.All(m => m.Role != role));
                if (target is null)
                    break;              // во всех командах эта роль уже есть
                target.Members.Add(p);
                pool.Remove(p);
            }
        }

        // Шаг 2 - остальные, по убыванию уровня.
        foreach (Participant p in pool)
            Weakest(teams, capacity, firstNumber, _ => true)!.Members.Add(p);

        // Шаг 3 - выравнивание обменом.
        Improve(teams);

        foreach (Team team in teams)
            team.Members.Sort((a, b) => a.Role != b.Role ? a.Role.CompareTo(b.Role) : b.Level.CompareTo(a.Level));
        return teams;
    }

    /// <summary>
    /// Распределение с учётом своих команд участников.
    /// 1. Свои команды не ломаются. Места участников, ждущих ответа капитана, считаются занятыми.
    /// 2. Неполные свои команды дополняются участниками без команды: сначала недостающими ролями,
    ///    затем любыми; берётся тот, с кем сила команды ближе к средней, среди равных - случайно.
    /// 3. Остальные участники без команды собираются в новые команды (<see cref="Build"/>), равенство - случайно.
    /// Учитываются только подтверждённые заявки. Одинаковый <paramref name="seed"/> - одинаковый результат.
    /// </summary>
    public static List<Team> Distribute(IEnumerable<Participant> participants, IEnumerable<TeamRecord> ownTeams,
        IEnumerable<JoinRequest> pendingRequests, int teamSize, int seed)
    {
        ArgumentNullException.ThrowIfNull(participants);
        ArgumentNullException.ThrowIfNull(ownTeams);
        ArgumentNullException.ThrowIfNull(pendingRequests);
        CheckSize(teamSize);
        var random = new Random(seed);

        List<Participant> confirmed = participants.Where(p => p.Status == RegistrationStatus.Confirmed)
                                                  .Select(p => p.Clone()).ToList();
        List<JoinRequest> waiting = pendingRequests.Where(r => r.Status == RequestStatus.Pending).ToList();
        var waitingIds = waiting.Select(r => r.ParticipantId).ToHashSet();

        // Шаг 1 - свои команды, как есть.
        var result = new List<Team>();
        foreach (TeamRecord record in ownTeams.OrderBy(t => t.Id))
        {
            var team = new Team
            {
                Number = result.Count + 1,
                Name = record.Name,
                OwnId = record.Id,
                CaptainId = record.CaptainId,
                Code = record.Code
            };
            team.Members.AddRange(confirmed.Where(p => p.TeamId == record.Id));
            if (team.Members.Count == 0)
                continue;               // никто из команды ещё не подтверждён
            foreach (JoinRequest r in waiting.Where(r => r.TeamId == record.Id))
                if (confirmed.FirstOrDefault(p => p.Id == r.ParticipantId) is Participant w)
                    team.ReservedRoles.Add(w.Role);
            result.Add(team);
        }
        var inOwn = result.SelectMany(t => t.Members).Select(m => m.Id).ToHashSet();
        List<Participant> pool = confirmed.Where(p => !inOwn.Contains(p.Id) && !waitingIds.Contains(p.Id))
                                          .OrderBy(p => p.Id).ToList();

        // Шаг 2 - дополнение своих команд, по одному человеку в команду за круг.
        double average = confirmed.Count == 0 ? 0 : confirmed.Average(p => p.Level);
        bool added = true;
        while (added && pool.Count > 0)
        {
            added = false;
            foreach (Team team in result.OrderByDescending(t => FreeSlots(t, teamSize)).ThenBy(t => t.Number))
            {
                if (pool.Count == 0 || FreeSlots(team, teamSize) <= 0)
                    continue;
                // Роль того, кто ждёт ответа капитана, уже «занята» - её не добавляем второй раз.
                List<Role> missing = team.MissingRoles().Except(team.ReservedRoles).ToList();
                List<Participant> candidates = pool.Where(p => missing.Contains(p.Role)).ToList();
                if (candidates.Count == 0)
                    candidates = pool;
                double target = average * (team.Members.Count + 1);
                double best = candidates.Min(p => Math.Abs(team.TotalLevel + p.Level - target));
                List<Participant> bestOnes = candidates
                    .Where(p => Math.Abs(Math.Abs(team.TotalLevel + p.Level - target) - best) < 1e-9).ToList();
                Participant chosen = bestOnes[random.Next(bestOnes.Count)];
                team.Members.Add(chosen);
                team.AddedIds.Add(chosen.Id);
                pool.Remove(chosen);
                added = true;
            }
        }

        // Шаг 3 - новые команды из оставшихся.
        result.AddRange(Build(pool, teamSize, random, result.Count + 1));
        foreach (Team team in result.Where(t => t.IsOwn))
            team.Members.Sort((a, b) => a.Id == team.CaptainId ? -1 : b.Id == team.CaptainId ? 1
                : a.Role != b.Role ? a.Role.CompareTo(b.Role) : b.Level.CompareTo(a.Level));
        return result;
    }

    /// <summary>Свободные места в команде с учётом ждущих ответа капитана.</summary>
    public static int FreeSlots(Team team, int teamSize) => teamSize - team.Members.Count - team.Reserved;

        /// <summary>Разница между самой сильной и самой слабой командой (0 - идеально ровно).</summary>
    public static int Spread(IReadOnlyCollection<Team> teams) =>
        teams.Count == 0 ? 0 : teams.Max(t => t.TotalLevel) - teams.Min(t => t.TotalLevel);

    // Команда с наименьшей суммой уровней среди подходящих и не заполненных;
    // при равенстве - где меньше людей, затем меньший номер.
    private static Team? Weakest(List<Team> teams, int[] capacity, int firstNumber, Func<Team, bool> suits) =>
        teams.Where(t => t.Members.Count < capacity[t.Number - firstNumber] && suits(t))
             .OrderBy(t => t.TotalLevel)
             .ThenBy(t => t.Members.Count)
             .ThenBy(t => t.Number)
             .FirstOrDefault();

    // Меняет местами двух участников разных команд, если обмен улучшает состав:
    // сначала - становится меньше недостающих ролей, при равенстве - суммы уровней ближе друг к другу
    // (меньше сумма квадратов сумм). Каждый обмен строго уменьшает пару неотрицательных целых чисел,
    // поэтому цикл конечен.
    private static void Improve(List<Team> teams)
    {
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int i = 0; i < teams.Count && !changed; i++)
            for (int j = i + 1; j < teams.Count && !changed; j++)
            {
                Team a = teams[i], b = teams[j];
                for (int x = 0; x < a.Members.Count && !changed; x++)
                for (int y = 0; y < b.Members.Count && !changed; y++)
                {
                    Participant pa = a.Members[x], pb = b.Members[y];
                    if (pa.Level == pb.Level && pa.Role == pb.Role)
                        continue;                   // обмен ничего не меняет
                    int missingBefore = a.MissingRoles().Count + b.MissingRoles().Count;
                    int squaresBefore = a.TotalLevel * a.TotalLevel + b.TotalLevel * b.TotalLevel;
                    a.Members[x] = pb;
                    b.Members[y] = pa;
                    int missingAfter = a.MissingRoles().Count + b.MissingRoles().Count;
                    int squaresAfter = a.TotalLevel * a.TotalLevel + b.TotalLevel * b.TotalLevel;
                    if (missingAfter < missingBefore || (missingAfter == missingBefore && squaresAfter < squaresBefore))
                    {
                        changed = true;
                    }
                    else
                    {
                        a.Members[x] = pa;              // не лучше - обмен отменяется
                        b.Members[y] = pb;
                    }
                }
            }
        }
    }

    private static void CheckSize(int teamSize)
    {
        if (teamSize < MinTeamSize || teamSize > MaxTeamSize)
            throw new ArgumentOutOfRangeException(nameof(teamSize),
                $"Размер команды должен быть от {MinTeamSize} до {MaxTeamSize}.");
    }
}
