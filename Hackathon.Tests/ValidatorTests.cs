using Hackathon.Core;

namespace Hackathon.Tests;

public class ValidatorTests
{
    private static List<ValidationError> Check(Participant p, params Participant[] others) =>
        ParticipantValidator.Validate(p, others);

    [Fact(DisplayName = "П-01 Верная заявка - ошибок нет")]
    public void ValidParticipantHasNoErrors() =>
        Assert.Empty(Check(TestData.Valid()));

    [Theory(DisplayName = "П-02 ФИО пустое или из пробелов")]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyName(string name)
    {
        Participant p = TestData.Valid(name: name);
        Assert.Equal([ValidationError.NameEmpty], Check(p));
    }

    [Fact(DisplayName = "П-03 ФИО из одного слова")]
    public void OneWordName() =>
        Assert.Equal([ValidationError.NameOneWord], Check(TestData.Valid(name: "Толғанай")));

    [Theory(DisplayName = "П-04 Граница длины ФИО: 60 можно, 61 нельзя")]
    [InlineData(60, false)]
    [InlineData(61, true)]
    public void NameLengthBoundary(int length, bool expectError)
    {
        Participant p = TestData.Valid(name: "А " + new string('б', length - 2));
        Assert.Equal(expectError, Check(p).Contains(ValidationError.NameTooLong));
    }

    [Theory(DisplayName = "П-05 Неверный формат e-mail")]
    [InlineData("tolganai")]
    [InlineData("tolganai@mail")]
    [InlineData("tol ganai@mail.kz")]
    [InlineData("a@b@mail.kz")]
    public void BadEmail(string email)
    {
        Participant p = TestData.Valid();
        p.Email = email;
        Assert.Equal([ValidationError.EmailFormat], Check(p));
    }

    [Fact(DisplayName = "П-06 E-mail не указан")]
    public void EmptyEmail()
    {
        Participant p = TestData.Valid();
        p.Email = " ";
        Assert.Equal([ValidationError.EmailEmpty], Check(p));
    }

    [Fact(DisplayName = "П-07 Повтор e-mail у другой заявки (регистр не важен)")]
    public void DuplicateEmail()
    {
        Participant first = TestData.Valid();
        first.Id = 1;
        Participant second = TestData.Valid();
        second.Email = first.Email.ToUpperInvariant();
        Assert.Equal([ValidationError.EmailDuplicate], Check(second, first));
    }

    [Fact(DisplayName = "П-08 Та же заявка при изменении - не повтор")]
    public void SameRecordIsNotDuplicate()
    {
        Participant p = TestData.Valid();
        p.Id = 5;
        Assert.Empty(Check(p, p.Clone()));
    }

    [Theory(DisplayName = "П-09 Уровень 1-3, вне диапазона - ошибка")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void LevelBoundary(int level, bool expectError) =>
        Assert.Equal(expectError, Check(TestData.Valid(level: level)).Contains(ValidationError.LevelOutOfRange));

    [Fact(DisplayName = "П-10 Учебное заведение можно не указывать")]
    public void InstitutionOptional() =>
        Assert.Empty(Check(TestData.Valid(institution: "")));

    [Fact(DisplayName = "П-11 Несколько ошибок сразу")]
    public void SeveralErrors()
    {
        Participant p = TestData.Valid(name: "", level: 9);
        p.Email = "нет";
        p.RegisteredAt = default;
        Assert.Equal(
            [ValidationError.NameEmpty, ValidationError.EmailFormat, ValidationError.LevelOutOfRange, ValidationError.DateMissing],
            Check(p));
    }
}
