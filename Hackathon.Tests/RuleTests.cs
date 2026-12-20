using Hackathon.Core;

namespace Hackathon.Tests;

/// <summary>Правила проверки полей: наследование от ParticipantRule и полиморфный вызов.</summary>
public class RuleTests
{
    [Fact(DisplayName = "Н-01 Все правила - наследники ParticipantRule, по одному на поле, в порядке полей окна")]
    public void RulesFormHierarchy()
    {
        Assert.All(ParticipantValidator.Rules, rule => Assert.IsAssignableFrom<ParticipantRule>(rule));
        Assert.Equal(
            ["FullName", "Email", "Institution", "Level", "RegisteredAt"],
            ParticipantValidator.Rules.Select(rule => rule.FieldName));
        Assert.Equal(3, ParticipantValidator.Rules.OfType<TextFieldRule>().Count());
    }

    [Fact(DisplayName = "Н-02 Один вызов Check через базовый тип - у каждого наследника своя ошибка")]
    public void PolymorphicCheck()
    {
        Participant bad = TestData.Valid(name: "Толғанай");
        bad.Email = "tolganai";
        bad.Institution = new string('а', 81);
        bad.Level = 5;
        bad.RegisteredAt = default;

        List<ValidationError?> found = [];
        foreach (ParticipantRule rule in ParticipantValidator.Rules)
            found.Add(rule.Check(bad, []));

        Assert.Equal(
            [ValidationError.NameOneWord, ValidationError.EmailFormat, ValidationError.InstitutionTooLong,
             ValidationError.LevelOutOfRange, ValidationError.DateMissing],
            found);
    }

    [Fact(DisplayName = "Н-03 Общее поведение TextFieldRule: обязательное пустое поле - ошибка, необязательное - нет")]
    public void RequiredAndOptionalText()
    {
        Participant p = TestData.Valid(name: "  ");
        p.Institution = "   ";
        Assert.Equal(ValidationError.NameEmpty, new FullNameRule().Check(p, []));
        Assert.Null(new InstitutionRule().Check(p, []));
        Assert.True(new FullNameRule().Required);
        Assert.False(new InstitutionRule().Required);
    }

    [Fact(DisplayName = "Н-04 Переопределённая ошибка длины: длинный e-mail - неверный формат, длинное ФИО - своя ошибка")]
    public void OverriddenTooLongError()
    {
        Participant p = TestData.Valid(name: "А " + new string('б', 70));
        p.Email = new string('a', 55) + "@mail.kz";
        Assert.Equal(ValidationError.NameTooLong, new FullNameRule().Check(p, []));
        Assert.Equal(ValidationError.EmailFormat, new EmailRule().Check(p, []));
    }
}
