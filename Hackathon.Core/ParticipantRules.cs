using System.Text.RegularExpressions;

namespace Hackathon.Core;

/// <summary>
/// Правило проверки одного поля заявки. Базовый класс иерархии: <see cref="ParticipantValidator"/> хранит правила
/// списком ссылок на этот тип и вызывает у каждого <see cref="Check"/>, не зная, какое это правило (полиморфизм).
/// </summary>
public abstract class ParticipantRule
{
    /// <summary>Поле заявки, к которому относится правило (для описания в отчёте и при отладке).</summary>
    public abstract string FieldName { get; }

    /// <summary>
    /// Проверяет заявку. Возвращает первую найденную ошибку поля или null, если поле верно.
    /// <paramref name="others"/> - уже зарегистрированные участники (нужны правилам, которые ищут повторы).
    /// </summary>
    public abstract ValidationError? Check(Participant participant, IEnumerable<Participant> others);
}

/// <summary>
/// Общий класс для текстовых полей: у них одинаковый порядок проверки - обрезать пробелы, проверить, что поле
/// заполнено (если обязательно), что оно не длиннее предела, а затем особые условия поля.
/// Наследник задаёт, какое поле читать, предел, ошибки и при необходимости переопределяет <see cref="CheckText"/>.
/// </summary>
public abstract class TextFieldRule : ParticipantRule
{
    /// <summary>Наибольшая длина значения после обрезки пробелов.</summary>
    public abstract int MaxLength { get; }

    /// <summary>Обязательно ли поле. Необязательное пустое поле считается верным.</summary>
    public virtual bool Required => true;

    /// <summary>Ошибка для пустого обязательного поля.</summary>
    protected virtual ValidationError EmptyError => throw new InvalidOperationException($"{FieldName}: поле необязательное");

    /// <summary>Ошибка для слишком длинного значения.</summary>
    protected abstract ValidationError TooLongError { get; }

    /// <summary>Значение поля из заявки.</summary>
    protected abstract string Read(Participant participant);

    /// <summary>Особые условия поля; вызывается для непустого значения допустимой длины. По умолчанию их нет.</summary>
    protected virtual ValidationError? CheckText(string text, Participant participant, IEnumerable<Participant> others) => null;

    public sealed override ValidationError? Check(Participant participant, IEnumerable<Participant> others)
    {
        string text = Read(participant).Trim();
        if (text.Length == 0)
            return Required ? EmptyError : null;
        if (text.Length > MaxLength)
            return TooLongError;
        return CheckText(text, participant, others);
    }
}

/// <summary>ФИО: обязательно, не длиннее 60 знаков, хотя бы два слова (фамилия и имя).</summary>
public sealed class FullNameRule : TextFieldRule
{
    public override string FieldName => nameof(Participant.FullName);
    public override int MaxLength => ParticipantValidator.MaxNameLength;
    protected override ValidationError EmptyError => ValidationError.NameEmpty;
    protected override ValidationError TooLongError => ValidationError.NameTooLong;
    protected override string Read(Participant participant) => participant.FullName;

    protected override ValidationError? CheckText(string text, Participant participant, IEnumerable<Participant> others) =>
        text.Contains(' ') ? null : ValidationError.NameOneWord;
}

/// <summary>E-mail: обязателен, вида «имя@домен.зона», не длиннее 60 знаков и не повторяет e-mail другой заявки.</summary>
public sealed partial class EmailRule : TextFieldRule
{
    // Адрес вида «имя@домен.зона»: без пробелов, одна «@», после неё есть точка.
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();

    public override string FieldName => nameof(Participant.Email);
    public override int MaxLength => ParticipantValidator.MaxEmailLength;
    protected override ValidationError EmptyError => ValidationError.EmailEmpty;

    // Слишком длинный адрес пользователю показывается как неверный формат.
    protected override ValidationError TooLongError => ValidationError.EmailFormat;
    protected override string Read(Participant participant) => participant.Email;

    protected override ValidationError? CheckText(string text, Participant participant, IEnumerable<Participant> others)
    {
        if (!EmailPattern().IsMatch(text))
            return ValidationError.EmailFormat;
        // запись с тем же номером не считается повтором: это та же заявка при изменении
        bool duplicate = others.Any(p => p.Id != participant.Id &&
                                         string.Equals(p.Email.Trim(), text, StringComparison.OrdinalIgnoreCase));
        return duplicate ? ValidationError.EmailDuplicate : null;
    }
}

/// <summary>Учебное заведение или место работы: можно не заполнять, но не длиннее 80 знаков.</summary>
public sealed class InstitutionRule : TextFieldRule
{
    public override string FieldName => nameof(Participant.Institution);
    public override int MaxLength => ParticipantValidator.MaxInstitutionLength;
    public override bool Required => false;
    protected override ValidationError TooLongError => ValidationError.InstitutionTooLong;
    protected override string Read(Participant participant) => participant.Institution;
}

/// <summary>Уровень подготовки: от <see cref="Participant.MinLevel"/> до <see cref="Participant.MaxLevel"/>.</summary>
public sealed class LevelRule : ParticipantRule
{
    public override string FieldName => nameof(Participant.Level);

    public override ValidationError? Check(Participant participant, IEnumerable<Participant> others) =>
        participant.Level is < Participant.MinLevel or > Participant.MaxLevel ? ValidationError.LevelOutOfRange : null;
}

/// <summary>Дата регистрации должна быть указана.</summary>
public sealed class RegistrationDateRule : ParticipantRule
{
    public override string FieldName => nameof(Participant.RegisteredAt);

    public override ValidationError? Check(Participant participant, IEnumerable<Participant> others) =>
        participant.RegisteredAt == default ? ValidationError.DateMissing : null;
}
