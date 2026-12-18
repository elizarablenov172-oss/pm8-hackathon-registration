namespace Hackathon.Core;

/// <summary>Настройки хакатона. Хранятся в файле вместе с заявками.</summary>
public sealed class HackathonSettings
{
    /// <summary>Сколько человек может быть в команде (своей и собранной программой).</summary>
    public int TeamSize { get; set; } = TeamBuilder.DefaultTeamSize;

    public HackathonSettings Clone() => (HackathonSettings)MemberwiseClone();
}

/// <summary>Команда, которую создал участник при регистрации. Создатель - капитан.</summary>
public sealed class TeamRecord
{
    public const int MaxNameLength = 30;

    public int Id { get; set; }

    public string Name { get; set; } = "";

    /// <summary>Код-приглашение без дефиса, 6 знаков (на экране - «ABC-123»).</summary>
    public string Code { get; set; } = "";

    /// <summary>Номер заявки капитана.</summary>
    public int CaptainId { get; set; }

    public DateTime CreatedAt { get; set; }

    public TeamRecord Clone() => (TeamRecord)MemberwiseClone();
}

/// <summary>Состояние запроса на вступление в команду.</summary>
public enum RequestStatus
{
    Pending,
    Accepted,
    Declined
}

/// <summary>Запрос участника на вступление в команду; отвечает капитан.</summary>
public sealed class JoinRequest
{
    public int Id { get; set; }

    public int ParticipantId { get; set; }

    public int TeamId { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public JoinRequest Clone() => (JoinRequest)MemberwiseClone();
}

/// <summary>Что участник выбирает в блоке «Команда» окна заявки.</summary>
public enum TeamChoiceKind
{
    /// <summary>Оставить как есть (при изменении заявки).</summary>
    Keep,

    /// <summary>Без команды - распределит программа.</summary>
    None,

    /// <summary>Создать свою команду и стать капитаном.</summary>
    Create,

    /// <summary>Вступить по коду-приглашению.</summary>
    JoinByCode,

    /// <summary>Отправить запрос капитану выбранной команды.</summary>
    Request
}

/// <summary>Выбор в блоке «Команда»: вид и нужное для него поле (название, код или номер команды).</summary>
public sealed record TeamChoice(TeamChoiceKind Kind, string? Name = null, string? Code = null, int? TeamId = null)
{
    public static readonly TeamChoice Keep = new(TeamChoiceKind.Keep);
    public static readonly TeamChoice None = new(TeamChoiceKind.None);
}

/// <summary>Ошибки в блоке «Команда» и в ответах на запросы. Текст на нужном языке подбирает окно.</summary>
public enum TeamError
{
    NameEmpty,
    NameTooLong,
    NameDuplicate,
    CodeEmpty,
    CodeNotFound,
    TeamFull,
    TeamNotChosen,
    TeamNotFound,
    AlreadyMember,
    RequestNotFound,
    SizeOutOfRange,
    SizeBelowTeam
}

/// <summary>Коды-приглашения: 6 знаков без похожих символов (нет O/0, I/1).</summary>
public static class InviteCode
{
    public const int Length = 6;
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Новый случайный код.</summary>
    public static string Create(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var chars = new char[Length];
        for (int i = 0; i < Length; i++)
            chars[i] = Alphabet[random.Next(Alphabet.Length)];
        return new string(chars);
    }

    /// <summary>Код, как его ввёл человек, - к виду хранения: без пробелов и дефисов, заглавными.</summary>
    public static string Normalize(string? text) =>
        new((text ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Код для показа: «ABC-123».</summary>
    public static string Format(string code) =>
        code.Length == Length ? code[..3] + "-" + code[3..] : code;
}
