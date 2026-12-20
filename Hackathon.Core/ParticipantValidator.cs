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

/// <summary>
/// Проверка заявки перед добавлением или изменением. Каждое поле проверяет своё правило - наследник
/// <see cref="ParticipantRule"/> (ParticipantRules.cs); здесь правила только перебираются по порядку полей формы.
/// </summary>
public static class ParticipantValidator
{
    public const int MaxNameLength = 60;
    public const int MaxEmailLength = 60;
    public const int MaxInstitutionLength = 80;

    /// <summary>Правила в порядке полей окна заявки: ошибки выводятся в этом же порядке.</summary>
    public static IReadOnlyList<ParticipantRule> Rules { get; } =
    [
        new FullNameRule(),
        new EmailRule(),
        new InstitutionRule(),
        new LevelRule(),
        new RegistrationDateRule()
    ];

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
        foreach (ParticipantRule rule in Rules)
        {
            if (rule.Check(participant, others) is { } error)
                errors.Add(error);
        }
        return errors;
    }
}
