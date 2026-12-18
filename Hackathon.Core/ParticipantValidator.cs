using System.Text.RegularExpressions;

namespace Hackathon.Core;

/// <summary>Ошибки проверки заявки. Текст сообщения на нужном языке подбирает окно.</summary>
public enum ValidationError
{
    NameEmpty,
    NameTooLong,
    NameOneWord,
    EmailEmpty,
    EmailFormat,
    EmailDuplicate,
    InstitutionTooLong,
    LevelOutOfRange,
    DateMissing
}

/// <summary>Проверка заявки перед добавлением или изменением.</summary>
public static partial class ParticipantValidator
{
    public const int MaxNameLength = 60;
    public const int MaxEmailLength = 60;
    public const int MaxInstitutionLength = 80;

    // Адрес вида «имя@домен.зона»: без пробелов, одна «@», после неё есть точка.
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();

    /// <summary>
    /// Возвращает список ошибок (пустой - заявка верна).
    /// <paramref name="others"/> - уже зарегистрированные участники; запись с тем же номером не считается повтором
    /// (это та же заявка при изменении).
    /// </summary>
    public static List<ValidationError> Validate(Participant participant, IEnumerable<Participant> others)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(others);
        var errors = new List<ValidationError>();

        string name = participant.FullName.Trim();
        if (name.Length == 0)
            errors.Add(ValidationError.NameEmpty);
        else if (name.Length > MaxNameLength)
            errors.Add(ValidationError.NameTooLong);
        else if (!name.Contains(' '))
            errors.Add(ValidationError.NameOneWord);

        string email = participant.Email.Trim();
        if (email.Length == 0)
            errors.Add(ValidationError.EmailEmpty);
        else if (email.Length > MaxEmailLength || !EmailPattern().IsMatch(email))
            errors.Add(ValidationError.EmailFormat);
        else if (others.Any(p => p.Id != participant.Id &&
                                 string.Equals(p.Email.Trim(), email, StringComparison.OrdinalIgnoreCase)))
            errors.Add(ValidationError.EmailDuplicate);

        if (participant.Institution.Trim().Length > MaxInstitutionLength)
            errors.Add(ValidationError.InstitutionTooLong);

        if (participant.Level < Participant.MinLevel || participant.Level > Participant.MaxLevel)
            errors.Add(ValidationError.LevelOutOfRange);

        if (participant.RegisteredAt == default)
            errors.Add(ValidationError.DateMissing);

        return errors;
    }
}
