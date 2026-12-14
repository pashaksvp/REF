namespace ReverseGanttChart.Models;

/// <summary>
/// Строковые названия ролей, которые попадают в JWT-токен, атрибуты [Authorize]
/// и ответы API. Роли из перечисления SubjectRole берутся через nameof,
/// чтобы строка не разошлась с самим перечислением.
/// </summary>
public static class RoleNames
{
    public const string Teacher = nameof(SubjectRole.Teacher);
    public const string Student = nameof(SubjectRole.Student);

    /// <summary>Пользователь не записан на предмет.</summary>
    public const string NotEnrolled = "NotEnrolled";

    /// <summary>Пользователь создал предмет.</summary>
    public const string Creator = "Creator";
}
