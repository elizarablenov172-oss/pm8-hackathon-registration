namespace Hackathon.Core;

/// <summary>Роль участника в команде хакатона.</summary>
public enum Role
{
    Backend,
    Frontend,
    Design,
    Analytics
}

/// <summary>Состояние заявки на участие. В команды попадают только подтверждённые.</summary>
public enum RegistrationStatus
{
    Pending,
    Confirmed,
    Cancelled
}

/// <summary>Заявка участника хакатона.</summary>
public sealed class Participant
{
    /// <summary>Наименьший уровень подготовки (новичок).</summary>
    public const int MinLevel = 1;

    /// <summary>Наибольший уровень подготовки (опытный).</summary>
    public const int MaxLevel = 3;

    /// <summary>Регистрационный номер; выдаёт реестр при добавлении.</summary>
    public int Id { get; set; }

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    /// <summary>Учебное заведение или место работы; можно не заполнять.</summary>
    public string Institution { get; set; } = "";

    public Role Role { get; set; }

    /// <summary>Уровень подготовки от <see cref="MinLevel"/> до <see cref="MaxLevel"/>.</summary>
    public int Level { get; set; } = MinLevel;

    public RegistrationStatus Status { get; set; } = RegistrationStatus.Pending;

    public DateTime RegisteredAt { get; set; }

    /// <summary>Своя команда участника (номер записи команды); null - без команды.</summary>
    public int? TeamId { get; set; }

    /// <summary>Копия записи: реестр хранит и отдаёт копии, чтобы запись нельзя было изменить в обход проверки.</summary>
    public Participant Clone() => (Participant)MemberwiseClone();
}
