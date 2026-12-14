namespace ReverseGanttChart.Services.JWT;

/// <summary>
/// Имена собственных claim'ов, которые JwtService записывает в токен,
/// а контроллеры читают из него. Значения менять нельзя без перевыпуска
/// токенов: уже выданные токены содержат именно эти имена.
/// </summary>
public static class AppClaimTypes
{
    /// <summary>Идентификатор пользователя (Guid).</summary>
    public const string UserId = "Id";

    /// <summary>Является ли пользователь преподавателем ("True"/"False").</summary>
    public const string IsTeacher = "IsTeacher";

    /// <summary>Есть ли у пользователя роль ассистента хотя бы в одном предмете.</summary>
    public const string IsAssist = "IsAssist";

    /// <summary>Роль пользователя в конкретном предмете.</summary>
    public static string SubjectRole(Guid subjectId) => $"Subject_{subjectId}_Role";
}
