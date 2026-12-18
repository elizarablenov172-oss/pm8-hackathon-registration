using Hackathon.Core;

namespace Hackathon.App.Ui;

/// <summary>
/// Надписи окна на русском и казахском. Казахские тексты переведены с помощью ИИ - их проверяет студентка.
/// </summary>
internal static class L
{
    /// <summary>true - казахский язык интерфейса.</summary>
    public static bool Kz { get; set; }

    /// <summary>Выбирает текст на текущем языке.</summary>
    public static string T(string ru, string kz) => Kz ? kz : ru;

    public static string Role(Role role) => role switch
    {
        Core.Role.Backend => "Бэкенд",
        Core.Role.Frontend => "Фронтенд",
        Core.Role.Design => "Дизайн",
        _ => T("Аналитика", "Аналитика")
    };

    public static string Status(RegistrationStatus status) => status switch
    {
        RegistrationStatus.Confirmed => T("Подтверждена", "Расталды"),
        RegistrationStatus.Pending => T("Ждёт", "Күтуде"),
        _ => T("Отменена", "Бас тартылды")
    };

    public static string Level(int level) => level switch
    {
        1 => T("новичок", "бастауыш"),
        2 => T("средний", "орта"),
        _ => T("опытный", "тәжірибелі")
    };

    /// <summary>«новичок (1 из 3)».</summary>
    public static string LevelLong(int level) => T($"{Level(level)} ({level} из 3)", $"{Level(level)} (3-тен {level})");

    /// <summary>Уровень с заглавной буквы - для фишек фильтра.</summary>
    public static string LevelTitle(int level)
    {
        string s = Level(level);
        return char.ToUpperInvariant(s[0]) + s[1..];
    }

    public static string Error(ValidationError error) => error switch
    {
        ValidationError.NameEmpty => T("ФИО не указано", "Аты-жөні көрсетілмеген"),
        ValidationError.NameTooLong => T($"ФИО длиннее {ParticipantValidator.MaxNameLength} символов",
            $"Аты-жөні {ParticipantValidator.MaxNameLength} таңбадан ұзын"),
        ValidationError.NameOneWord => T("Нужны хотя бы фамилия и имя (два слова)",
            "Кемінде тегі мен аты керек (екі сөз)"),
        ValidationError.EmailEmpty => T("E-mail не указан", "E-mail көрсетілмеген"),
        ValidationError.EmailFormat => T("E-mail в неверном формате (пример: name@mail.kz)",
            "E-mail пішімі қате (мысалы: name@mail.kz)"),
        ValidationError.EmailDuplicate => T("Заявка с таким e-mail уже есть", "Мұндай e-mail-мен өтінім бар"),
        ValidationError.InstitutionTooLong => T(
            $"Название заведения длиннее {ParticipantValidator.MaxInstitutionLength} символов",
            $"Оқу орнының атауы {ParticipantValidator.MaxInstitutionLength} таңбадан ұзын"),
        ValidationError.LevelOutOfRange => T("Уровень должен быть от 1 до 3", "Деңгей 1-ден 3-ке дейін болуы керек"),
        _ => T("Не указана дата регистрации", "Тіркелген күні көрсетілмеген")
    };

    public static string TeamError(TeamError error) => error switch
    {
        Core.TeamError.NameEmpty => T("Введите название команды", "Команда атауын енгізіңіз"),
        Core.TeamError.NameTooLong => T($"Название команды длиннее {TeamRecord.MaxNameLength} символов",
            $"Команда атауы {TeamRecord.MaxNameLength} таңбадан ұзын"),
        Core.TeamError.NameDuplicate => T("Команда с таким названием уже есть", "Мұндай атаулы команда бар"),
        Core.TeamError.CodeEmpty => T("Введите код-приглашение", "Шақыру кодын енгізіңіз"),
        Core.TeamError.CodeNotFound => T("Команды с таким кодом нет", "Мұндай кодпен команда жоқ"),
        Core.TeamError.TeamFull => T("В команде нет свободных мест", "Командада бос орын жоқ"),
        Core.TeamError.TeamNotChosen => T("Выберите команду из списка", "Тізімнен команданы таңдаңыз"),
        Core.TeamError.TeamNotFound => T("Команда не найдена", "Команда табылмады"),
        Core.TeamError.AlreadyMember => T("Участник уже в этой команде", "Қатысушы осы командада"),
        Core.TeamError.RequestNotFound => T("Запрос уже обработан", "Сұраныс өңделіп қойған"),
        Core.TeamError.SizeOutOfRange => T($"Размер команды - от {TeamBuilder.MinTeamSize} до {TeamBuilder.MaxTeamSize}",
            $"Команда өлшемі - {TeamBuilder.MinTeamSize}-ден {TeamBuilder.MaxTeamSize}-ге дейін"),
        _ => T("В одной из своих команд уже больше людей", "Өз командалардың бірінде адам одан көп")
    };

    /// <summary>«2 из 4» - занятые места команды.</summary>
    public static string Places(int occupied, int size) => T($"{occupied} из {size}", $"{size}-тен {occupied}");

    /// <summary>Название команды для карточки и файла: своя - «Байтерек», собранная программой - «Команда 4».</summary>
    public static string TeamTitle(Team team) => team.Name ?? TeamNameShort(team.Number);

    /// <summary>«1 заявка», «3 заявки», «24 заявки»; на казахском слово не меняется.</summary>
    public static string Requests(int n)
    {
        if (Kz)
            return $"{n} ӨТІНІМ";
        int last2 = n % 100, last = n % 10;
        string word = last2 is >= 11 and <= 14 ? "ЗАЯВОК"
            : last == 1 ? "ЗАЯВКА"
            : last is >= 2 and <= 4 ? "ЗАЯВКИ"
            : "ЗАЯВОК";
        return $"{n} {word}";
    }

    public static string TeamName(int number) => T($"КОМАНДА {number}", $"{number}-КОМАНДА");

    public static string TeamNameShort(int number) => T($"Команда {number}", $"{number}-команда");

    public static string People(int n) => T($"{n} чел.", $"{n} адам");
}
