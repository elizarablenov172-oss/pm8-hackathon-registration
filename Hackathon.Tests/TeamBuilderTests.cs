using Hackathon.Core;

namespace Hackathon.Tests;

public class TeamBuilderTests
{
    [Theory(DisplayName = "К-01 Число команд: участники / размер с округлением вверх")]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 1)]
    [InlineData(8, 4, 2)]
    [InlineData(9, 4, 3)]
    [InlineData(19, 4, 5)]
    public void TeamCount(int people, int size, int expected) =>
        Assert.Equal(expected, TeamBuilder.TeamCount(people, size));

    [Theory(DisplayName = "К-02 Размер команды вне 2-6 - ошибка")]
    [InlineData(1)]
    [InlineData(7)]
    public void BadSize(int size) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TeamBuilder.Build([], size));

    [Fact(DisplayName = "К-03 Нет участников - нет команд")]
    public void NoParticipants() =>
        Assert.Empty(TeamBuilder.Build([], 4));

    [Fact(DisplayName = "К-04 В команды попадают только подтверждённые")]
    public void OnlyConfirmed()
    {
        Participant pending = TestData.Valid(status: RegistrationStatus.Pending);
        Participant cancelled = TestData.Valid(status: RegistrationStatus.Cancelled);
        Participant ok = TestData.Valid();
        pending.Id = 1; cancelled.Id = 2; ok.Id = 3;
        List<Team> teams = TeamBuilder.Build([pending, cancelled, ok], 4);
        Assert.Single(teams);
        Assert.Equal([3], teams[0].Members.Select(m => m.Id));
    }

    [Fact(DisplayName = "К-05 Каждый подтверждённый ровно в одной команде")]
    public void EveryoneOnce()
    {
        List<Team> teams = TeamBuilder.Build(TestData.Demo().All(), 4);
        List<int> ids = teams.SelectMany(t => t.Members).Select(m => m.Id).ToList();
        Assert.Equal(19, ids.Count);
        Assert.Equal(19, ids.Distinct().Count());
    }

    [Fact(DisplayName = "К-06 Размеры команд отличаются не больше чем на 1")]
    public void SizesEven()
    {
        List<Team> teams = TeamBuilder.Build(TestData.Demo().All(), 4);
        Assert.Equal([4, 4, 4, 4, 3], teams.Select(t => t.Members.Count));
    }

    [Fact(DisplayName = "К-07 Если людей роли хватает, она есть в каждой команде")]
    public void RolesCovered()
    {
        List<Team> teams = TeamBuilder.Build(TestData.Demo().All(), 4);
        // Бэкендеров 6, фронтендеров 5, аналитиков 5 - на 5 команд хватает.
        Assert.All(teams, t => Assert.DoesNotContain(Role.Backend, t.MissingRoles()));
        Assert.All(teams, t => Assert.DoesNotContain(Role.Frontend, t.MissingRoles()));
        Assert.All(teams, t => Assert.DoesNotContain(Role.Analytics, t.MissingRoles()));
        // Дизайнеров 3 - в двух командах дизайнера нет.
        Assert.Equal(2, teams.Count(t => t.MissingRoles().Contains(Role.Design)));
    }

    [Fact(DisplayName = "К-08 Учебный набор: суммы уровней команд различаются не больше чем на 1")]
    public void DemoBalanced()
    {
        List<Team> teams = TeamBuilder.Build(TestData.Demo().All(), 4);
        Assert.Equal(38, teams.Sum(t => t.TotalLevel));
        Assert.True(TeamBuilder.Spread(teams) <= 1, $"разброс {TeamBuilder.Spread(teams)}");
    }

    [Fact(DisplayName = "К-09 Два сильных не попадают в одну команду")]
    public void StrongSplit()
    {
        List<Participant> people = TestData.Numbered(
            (Role.Backend, 3), (Role.Backend, 3), (Role.Frontend, 1), (Role.Frontend, 1));
        List<Team> teams = TeamBuilder.Build(people, 2);
        Assert.All(teams, t => Assert.Equal(4, t.TotalLevel));
        Assert.All(teams, t => Assert.Empty(t.MissingRoles().Where(r => r is Role.Backend or Role.Frontend)));
    }

    [Fact(DisplayName = "К-10 Результат не зависит от порядка заявок в списке")]
    public void Deterministic()
    {
        List<Participant> all = TestData.Demo().All();
        List<Participant> reversed = Enumerable.Reverse(all).ToList();
        string Layout(List<Team> teams) =>
            string.Join("|", teams.Select(t => string.Join(",", t.Members.Select(m => m.Id).Order())));
        Assert.Equal(Layout(TeamBuilder.Build(all, 4)), Layout(TeamBuilder.Build(reversed, 4)));
    }

    [Fact(DisplayName = "К-11 Исходные заявки не меняются")]
    public void SourceUntouched()
    {
        List<Participant> all = TestData.Demo().All();
        List<Team> teams = TeamBuilder.Build(all, 4);
        teams[0].Members[0].FullName = "Изменено";
        Assert.DoesNotContain(all, p => p.FullName == "Изменено");
    }

    [Fact(DisplayName = "К-12 Маленькие команды: недостающих ролей не больше неизбежного")]
    public void SmallTeamsRolesMinimal()
    {
        List<Team> teams = TeamBuilder.Build(TestData.Demo().All(), 3);
        // 19 человек по 3 -> 7 команд: пять по 3 (минимум 1 роль не хватает), две по 2 (минимум 2).
        Assert.Equal([3, 3, 3, 3, 3, 2, 2], teams.Select(t => t.Members.Count));
        Assert.Equal(5 * 1 + 2 * 2, teams.Sum(t => t.MissingRoles().Count));
        Assert.All(teams, t => Assert.Equal(t.Members.Count, t.Members.Select(m => m.Role).Distinct().Count()));
        Assert.True(TeamBuilder.Spread(teams) <= 1);
    }
}
