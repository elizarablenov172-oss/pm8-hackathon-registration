using Hackathon.Core;

namespace Hackathon.Tests;

public class RegistryTests
{
    [Fact(DisplayName = "Р-01 Пустой реестр: 0 заявок, поиск и отбор ничего не находят")]
    public void EmptyRegistry()
    {
        var r = new Registry();
        Assert.Equal(0, r.Count);
        Assert.Null(r.Find(1));
        Assert.Empty(r.Filter(new ParticipantFilter()));
        Assert.All(r.CountByStatus().Values, v => Assert.Equal(0, v));
    }

    [Fact(DisplayName = "Р-02 Добавление выдаёт номера по порядку")]
    public void AddGivesSequentialIds()
    {
        var r = new Registry();
        Assert.Equal(1, r.Add(TestData.Valid()));
        Assert.Equal(2, r.Add(TestData.Valid()));
        Assert.Equal(2, r.Count);
    }

    [Fact(DisplayName = "Р-03 Номер удалённой заявки повторно не выдаётся")]
    public void RemovedIdNotReused()
    {
        var r = new Registry();
        r.Add(TestData.Valid());
        int second = r.Add(TestData.Valid());
        Assert.True(r.Remove(second));
        Assert.Equal(3, r.Add(TestData.Valid()));
    }

    [Fact(DisplayName = "Р-04 Неверная заявка не добавляется, ошибки в исключении")]
    public void InvalidNotAdded()
    {
        var r = new Registry();
        RegistryException ex = Assert.Throws<RegistryException>(() => r.Add(TestData.Valid(name: "Один")));
        Assert.Equal([ValidationError.NameOneWord], ex.Errors);
        Assert.Equal(0, r.Count);
        Assert.Equal(0, r.LastId);
    }

    [Fact(DisplayName = "Р-05 Пробелы по краям убираются при сохранении")]
    public void FieldsTrimmed()
    {
        var r = new Registry();
        Participant p = TestData.Valid(name: "  Ким Анна  ");
        int id = r.Add(p);
        Assert.Equal("Ким Анна", r.Find(id)!.FullName);
    }

    [Fact(DisplayName = "Р-06 Изменение заявки")]
    public void UpdateChangesRecord()
    {
        var r = new Registry();
        int id = r.Add(TestData.Valid(level: 1));
        Participant p = r.Find(id)!;
        p.Level = 3;
        p.Status = RegistrationStatus.Cancelled;
        r.Update(p);
        Assert.Equal(3, r.Find(id)!.Level);
        Assert.Equal(RegistrationStatus.Cancelled, r.Find(id)!.Status);
    }

    [Fact(DisplayName = "Р-07 Изменение несуществующей заявки - ошибка")]
    public void UpdateMissing()
    {
        var r = new Registry();
        Participant p = TestData.Valid();
        p.Id = 42;
        Assert.Throws<RegistryException>(() => r.Update(p));
    }

    [Fact(DisplayName = "Р-08 Удаление несуществующей заявки возвращает false")]
    public void RemoveMissing() =>
        Assert.False(new Registry().Remove(7));

    [Fact(DisplayName = "Р-09 Реестр отдаёт копии: правка снаружи не меняет данные")]
    public void ReturnsCopies()
    {
        var r = new Registry();
        int id = r.Add(TestData.Valid(level: 1));
        r.Find(id)!.Level = 3;
        r.All()[0].Level = 3;
        Assert.Equal(1, r.Find(id)!.Level);
    }

    [Fact(DisplayName = "Р-10 Учебный набор: 24 заявки, 19 / 4 / 1 по статусам")]
    public void DemoCounts()
    {
        Registry r = TestData.Demo();
        Assert.Equal(24, r.Count);
        Dictionary<RegistrationStatus, int> c = r.CountByStatus();
        Assert.Equal(19, c[RegistrationStatus.Confirmed]);
        Assert.Equal(4, c[RegistrationStatus.Pending]);
        Assert.Equal(1, c[RegistrationStatus.Cancelled]);
    }

    [Fact(DisplayName = "Р-11 Отбор по роли и уровню")]
    public void FilterRoleAndLevel()
    {
        List<Participant> found = TestData.Demo().Filter(new ParticipantFilter(Role: Role.Backend, Level: 3));
        Assert.Equal([1, 12], found.Select(p => p.Id));
    }

    [Theory(DisplayName = "Р-12 Поиск по фрагменту ФИО, почты, заведения: 0 / 1 / много")]
    [InlineData("Шекспир", 0)]
    [InlineData("ТОМИРИС", 1)]
    [InlineData("аманжолова", 4)]
    [InlineData("example.kz", 24)]
    public void FilterText(string text, int expected) =>
        Assert.Equal(expected, TestData.Demo().Filter(new ParticipantFilter(Text: text)).Count);

    [Fact(DisplayName = "Р-13 Отбор по статусу вместе с поиском")]
    public void FilterStatusAndText()
    {
        List<Participant> found = TestData.Demo()
            .Filter(new ParticipantFilter(Status: RegistrationStatus.Pending, Text: "колледж"));
        Assert.Equal([21, 23], found.Select(p => p.Id));
    }

    [Fact(DisplayName = "Р-14 Подтверждённые по ролям")]
    public void ConfirmedByRole()
    {
        Dictionary<Role, int> c = TestData.Demo().ConfirmedByRole();
        Assert.Equal(6, c[Role.Backend]);
        Assert.Equal(5, c[Role.Frontend]);
        Assert.Equal(3, c[Role.Design]);
        Assert.Equal(5, c[Role.Analytics]);
    }

    [Fact(DisplayName = "Р-15 Список заведений без повторов и пустых")]
    public void Institutions() =>
        Assert.Equal(4, TestData.Demo().Institutions().Count);
}
