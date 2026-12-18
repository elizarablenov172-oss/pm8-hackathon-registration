using Hackathon.Core;

namespace Hackathon.Tests;

public sealed class OwnTeamTests : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "хакатон_команды_" + Guid.NewGuid().ToString("N"));

    public OwnTeamTests() => Directory.CreateDirectory(dir);

    public void Dispose() => Directory.Delete(dir, recursive: true);

    // Реестр с одним капитаном и его командой «Байтерек».
    private static (Registry Registry, TeamRecord Team) WithTeam(int teamSize = 4)
    {
        var r = new Registry { CodeRandom = new Random(1) };
        r.SetTeamSize(teamSize);
        r.Add(TestData.Valid(Role.Backend, 3), new TeamChoice(TeamChoiceKind.Create, Name: "Байтерек"));
        return (r, r.Teams().Single());
    }

    [Fact(DisplayName = "С-01 Создатель команды - её капитан, код из 6 знаков")]
    public void CreateMakesCaptain()
    {
        (Registry r, TeamRecord team) = WithTeam();
        Assert.Equal("Байтерек", team.Name);
        Assert.Equal(1, team.CaptainId);
        Assert.Equal(InviteCode.Length, team.Code.Length);
        Assert.Equal(team.Id, r.Find(1)!.TeamId);
    }

    [Fact(DisplayName = "С-02 Вступление по коду: дефис, пробелы и строчные буквы не мешают")]
    public void JoinByCode()
    {
        (Registry r, TeamRecord team) = WithTeam();
        string typed = " " + InviteCode.Format(team.Code).ToLowerInvariant() + " ";
        int id = r.Add(TestData.Valid(Role.Design), new TeamChoice(TeamChoiceKind.JoinByCode, Code: typed));
        Assert.Equal(team.Id, r.Find(id)!.TeamId);
        Assert.Equal(2, r.Occupied(team.Id));
    }

    [Fact(DisplayName = "С-03 Неверный код - заявка не добавляется")]
    public void WrongCodeRejected()
    {
        (Registry r, _) = WithTeam();
        RegistryException ex = Assert.Throws<RegistryException>(() =>
            r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: "ZZZ-999")));
        Assert.Equal([TeamError.CodeNotFound], ex.TeamErrors);
        Assert.Equal(1, r.Count);
    }

    [Fact(DisplayName = "С-04 Размер из настроек хакатона: в полную команду не вступить")]
    public void FullTeamRejected()
    {
        (Registry r, TeamRecord team) = WithTeam(teamSize: 2);
        r.Add(TestData.Valid(Role.Design), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        Assert.True(r.IsFull(team.Id));
        RegistryException ex = Assert.Throws<RegistryException>(() =>
            r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code)));
        Assert.Equal([TeamError.TeamFull], ex.TeamErrors);
    }

    [Fact(DisplayName = "С-05 Запрос капитану: до ответа участник без команды, после «Принять» - в команде")]
    public void RequestAccepted()
    {
        (Registry r, TeamRecord team) = WithTeam();
        int id = r.Add(TestData.Valid(Role.Frontend), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        Assert.Null(r.Find(id)!.TeamId);
        JoinRequest request = Assert.Single(r.PendingRequests(team.Id));
        r.AcceptRequest(request.Id);
        Assert.Equal(team.Id, r.Find(id)!.TeamId);
        Assert.Empty(r.PendingRequests());
    }

    [Fact(DisplayName = "С-06 «Отклонить»: участник остаётся без команды, запрос закрыт")]
    public void RequestDeclined()
    {
        (Registry r, TeamRecord team) = WithTeam();
        int id = r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        r.DeclineRequest(r.PendingRequests().Single().Id);
        Assert.Null(r.Find(id)!.TeamId);
        Assert.Empty(r.PendingRequests());
        Assert.Equal(RequestStatus.Declined, r.AllRequests().Single().Status);
    }

    [Fact(DisplayName = "С-07 Принять запрос в заполненную команду нельзя")]
    public void AcceptIntoFullTeam()
    {
        (Registry r, TeamRecord team) = WithTeam(teamSize: 2);
        r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        RegistryException ex = Assert.Throws<RegistryException>(() =>
            r.AcceptRequest(r.PendingRequests().Single().Id));
        Assert.Equal([TeamError.TeamFull], ex.TeamErrors);
    }

    [Fact(DisplayName = "С-08 Названия команд не повторяются (без учёта регистра), пустое - ошибка")]
    public void TeamNameChecks()
    {
        (Registry r, _) = WithTeam();
        Assert.Equal([TeamError.NameDuplicate],
            r.CheckTeamChoice(new TeamChoice(TeamChoiceKind.Create, Name: "байтерек"), null));
        Assert.Equal([TeamError.NameEmpty],
            r.CheckTeamChoice(new TeamChoice(TeamChoiceKind.Create, Name: "  "), null));
        Assert.Equal([TeamError.NameTooLong],
            r.CheckTeamChoice(new TeamChoice(TeamChoiceKind.Create, Name: new string('А', 31)), null));
    }

    [Fact(DisplayName = "С-09 Капитан ушёл - капитаном становится следующий; ушли все - команды нет")]
    public void CaptainLeaves()
    {
        (Registry r, TeamRecord team) = WithTeam();
        int second = r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        r.Update(r.Find(1)!, TeamChoice.None);
        Assert.Equal(second, r.FindTeam(team.Id)!.CaptainId);
        Assert.True(r.Remove(second));
        Assert.Empty(r.Teams());
    }

    [Fact(DisplayName = "С-10 Удаление заявки удаляет и её запросы")]
    public void RemoveDropsRequests()
    {
        (Registry r, TeamRecord team) = WithTeam();
        int id = r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        r.Remove(id);
        Assert.Empty(r.AllRequests());
    }

    [Fact(DisplayName = "С-11 Изменение заявки без выбора команды команду не меняет")]
    public void UpdateKeepsTeam()
    {
        (Registry r, TeamRecord team) = WithTeam();
        Participant p = r.Find(1)!;
        p.Level = 2;
        p.TeamId = null;            // поле в обход блока «Команда» не действует
        r.Update(p);
        Assert.Equal(team.Id, r.Find(1)!.TeamId);
    }

    [Fact(DisplayName = "С-12 Файл: команды, запросы и размер команды сохраняются и читаются")]
    public void StorageRoundTrip()
    {
        (Registry r, TeamRecord team) = WithTeam(teamSize: 5);
        r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        var storage = new JsonRegistryStorage(Path.Combine(dir, "файл.json"));
        storage.Save(r);
        Registry loaded = storage.Load();
        Assert.Equal(5, loaded.TeamSize);
        Assert.Equal(team.Code, loaded.FindTeamByCode(team.Code)!.Code);
        Assert.Single(loaded.PendingRequests(team.Id));
        Assert.Equal(team.Id, loaded.Find(1)!.TeamId);
    }

    [Fact(DisplayName = "С-13 Файл прежней версии (без команд и настроек) читается")]
    public void OldFileLoads()
    {
        string path = Path.Combine(dir, "старый.json");
        File.WriteAllText(path, """
            {"lastId": 1, "participants": [{"id": 1, "fullName": "Ким Анна", "email": "a@b.kz",
             "role": "Design", "level": 2, "status": "Confirmed", "registeredAt": "2026-12-01T10:00:00"}]}
            """);
        Registry r = new JsonRegistryStorage(path).Load();
        Assert.Equal(TeamBuilder.DefaultTeamSize, r.TeamSize);
        Assert.Empty(r.Teams());
        Assert.Null(r.Find(1)!.TeamId);
    }

    [Fact(DisplayName = "С-14 Файл со ссылкой на несуществующую команду - ошибка файла")]
    public void BrokenLinkRejected()
    {
        string path = Path.Combine(dir, "битый.json");
        File.WriteAllText(path, """
            {"lastId": 1, "participants": [{"id": 1, "fullName": "Ким Анна", "email": "a@b.kz",
             "role": "Design", "level": 2, "status": "Confirmed", "registeredAt": "2026-12-01T10:00:00",
             "teamId": 7}]}
            """);
        Assert.Throws<StorageException>(() => new JsonRegistryStorage(path).Load());
    }

    [Fact(DisplayName = "С-15 Размер команды вне 2-6 в настройках - ошибка")]
    public void BadTeamSize()
    {
        var r = new Registry();
        RegistryException ex = Assert.Throws<RegistryException>(() => r.SetTeamSize(7));
        Assert.Equal([TeamError.SizeOutOfRange], ex.TeamErrors);
    }

    [Fact(DisplayName = "С-16 Размер в настройках не меньше своей команды; поиск находит по названию команды")]
    public void SizeNotBelowTeamAndSearch()
    {
        (Registry r, TeamRecord team) = WithTeam();
        r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        r.Add(TestData.Valid(), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        RegistryException ex = Assert.Throws<RegistryException>(() => r.SetTeamSize(2));
        Assert.Equal([TeamError.SizeBelowTeam], ex.TeamErrors);
        r.SetTeamSize(3);
        Assert.Equal(3, r.Filter(new ParticipantFilter(Text: "байтер")).Count);
    }

    [Fact(DisplayName = "Р-К-01 Свои команды не ломаются, неполные дополняются недостающими ролями")]
    public void OwnTeamsKeptAndFilled()
    {
        (Registry r, TeamRecord team) = WithTeam();
        r.Add(TestData.Valid(Role.Frontend, 2), new TeamChoice(TeamChoiceKind.JoinByCode, Code: team.Code));
        r.Add(TestData.Valid(Role.Backend, 2));
        r.Add(TestData.Valid(Role.Design, 2));
        r.Add(TestData.Valid(Role.Analytics, 1));
        List<Team> teams = TeamBuilder.Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed: 5);
        Assert.Equal(2, teams.Count);                               // лишний бэкенд - в новой команде
        Team own = teams[0];
        Assert.Equal("Байтерек", own.Name);
        Assert.Equal(1, own.Members[0].Id);                         // капитан первым
        Assert.Equal(4, own.Members.Count);
        Assert.Empty(own.MissingRoles());                           // добавлены дизайнер и аналитик
        Assert.Equal([4, 5], own.AddedIds.Order());
    }

    [Fact(DisplayName = "Р-К-02 Участник, ждущий ответа капитана, не распределяется, место за ним")]
    public void WaitingNotDistributed()
    {
        (Registry r, TeamRecord team) = WithTeam(teamSize: 2);
        int waiting = r.Add(TestData.Valid(Role.Design), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        r.Add(TestData.Valid(Role.Frontend));
        List<Team> teams = TeamBuilder.Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed: 1);
        Assert.Equal(1, teams[0].Reserved);
        Assert.Single(teams[0].Members);                            // свободное место занято запросом
        Assert.DoesNotContain(teams.SelectMany(t => t.Members), m => m.Id == waiting);
        Assert.Equal(2, teams.Count);                               // фронтенд - в новой команде
    }

    [Fact(DisplayName = "Р-К-06 Роль ждущего ответа капитана не добавляется второй раз")]
    public void ReservedRoleCounted()
    {
        (Registry r, TeamRecord team) = WithTeam();            // капитан - бэкенд
        r.Add(TestData.Valid(Role.Analytics, 2), new TeamChoice(TeamChoiceKind.Request, TeamId: team.Id));
        int analyst = r.Add(TestData.Valid(Role.Analytics, 2));
        int designer = r.Add(TestData.Valid(Role.Design, 2));
        r.SetTeamSize(3);
        List<Team> teams = TeamBuilder.Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed: 1);
        Assert.Equal([designer], teams[0].AddedIds);           // аналитик уже ждёт ответа - добавлен дизайнер
        Assert.DoesNotContain(teams[0].Members, m => m.Id == analyst);
    }

    [Fact(DisplayName = "Р-К-03 Учебный набор: каждый подтверждённый ровно один раз, кроме ждущих ответа")]
    public void DemoDistribution()
    {
        Registry r = TestData.Demo();
        List<Team> teams = TeamBuilder.Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed: 1);
        List<int> ids = teams.SelectMany(t => t.Members).Select(m => m.Id).ToList();
        Assert.Equal(17, ids.Count);                                // 19 подтверждённых - 2 ждут ответа
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(["Байтерек", "QazCode", "Altai Devs", null, null], teams.Select(t => t.Name));
        Assert.All(teams, t => Assert.True(t.Members.Count + t.Reserved <= r.TeamSize));
        Assert.Equal([8, 10, 16, 24], teams[1].Members.Select(m => m.Id).Order());   // QazCode полная - состав прежний
        Assert.Empty(teams[1].AddedIds);
    }

    [Fact(DisplayName = "Р-К-04 Одинаковое зерно - одинаковый состав; разные зёрна дают другие варианты")]
    public void SeedRepeatable()
    {
        Registry r = TestData.Demo();
        string Layout(int seed) => string.Join("|", TeamBuilder
            .Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed)
            .Select(t => string.Join(",", t.Members.Select(m => m.Id).Order())));
        Assert.Equal(Layout(7), Layout(7));
        Assert.True(Enumerable.Range(1, 20).Select(Layout).Distinct().Count() > 1);
    }

    [Fact(DisplayName = "Р-К-05 Новые команды из людей без команды - равные по силе")]
    public void NewTeamsBalanced()
    {
        Registry r = TestData.Demo();
        List<Team> teams = TeamBuilder.Distribute(r.All(), r.Teams(), r.PendingRequests(), r.TeamSize, seed: 3);
        List<Team> generated = teams.Where(t => !t.IsOwn).ToList();
        Assert.Equal(2, generated.Count);
        Assert.True(TeamBuilder.Spread(generated) <= 1, $"разброс {TeamBuilder.Spread(generated)}");
    }
}
