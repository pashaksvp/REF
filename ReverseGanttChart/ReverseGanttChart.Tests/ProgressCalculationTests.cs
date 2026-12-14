using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ReverseGanttChart.Models.Project.ReverseGanttChart.Models.Project;
using ReverseGanttChart.Services.Project;
using ReverseGanttChart.Tests.Infrastructure;

namespace ReverseGanttChart.Tests;

/// <summary>
/// Тесты расчёта процента прогресса команды по этапам задачи.
///
/// Формула «выполнено / всего * 100, а при 0 этапов — 0» скопирована в ProjectService
/// в пять методов и ещё раз в TeamProgressDto.Progress. Тесты написаны ДО рефакторинга
/// и проходят через публичные методы, где живут копии, чтобы после объединения формулы
/// в одном месте доказать, что поведение не изменилось.
///
/// Атрибут Trait("Technique", ...) указывает приём тестирования
/// из «Совершенного кода» С. Макконнелла, гл. 22.3.
/// </summary>
public class ProgressCalculationTests : IDisposable
{
    private const int Precision = 6;

    private readonly TestDatabase _db = new();
    private readonly ProjectService _service;

    private readonly Models.User _teacher;
    private readonly Models.Subject _subject;
    private readonly Models.Team.Team _team;
    private readonly Models.Project.Project _project;

    public ProgressCalculationTests()
    {
        _service = new ProjectService(_db.Context);
        _teacher = _db.AddUser("Преподаватель");
        _subject = _db.AddSubject(_teacher);
        _team = _db.AddTeam(_subject, _teacher);
        _project = _db.AddProject(_subject, _teacher);
    }

    public void Dispose() => _db.Dispose();

    // ---------- GetTeamTaskProgressAsync: прогресс одной команды по одной задаче ----------

    [Fact]
    [Trait("Technique", "Анализ граничных условий: всего этапов = 0 (защита от деления на ноль)")]
    public async Task GetTeamTaskProgress_TaskWithoutStages_ProgressIsZero()
    {
        var task = _db.AddTask(_project);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(0, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Анализ граничных условий: нижняя граница, выполнено 0 из N")]
    public async Task GetTeamTaskProgress_NoStagesCompleted_ProgressIsZero()
    {
        var task = _db.AddTask(_project);
        _db.AddStages(task, 3);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(0, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Анализ граничных условий: верхняя граница, выполнено N из N")]
    public async Task GetTeamTaskProgress_AllStagesCompleted_ProgressIsHundred()
    {
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 3);
        _db.CompleteStages(stages, _team, count: 3);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(100, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Тесты, облегчающие проверку вручную: 1 из 4 = 25 %")]
    public async Task GetTeamTaskProgress_OneOfFourStagesCompleted_ProgressIsTwentyFive()
    {
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 4);
        _db.CompleteStages(stages, _team, count: 1);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(25, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Предугадывание ошибок: целочисленное деление дало бы 0 вместо 33,33")]
    public async Task GetTeamTaskProgress_OneOfThreeStagesCompleted_ProgressIsFractional()
    {
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 3);
        _db.CompleteStages(stages, _team, count: 1);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(100.0 / 3, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Классы хороших данных: запись прогресса есть, но этап не выполнен")]
    public async Task GetTeamTaskProgress_StageProgressRecordNotCompleted_IsNotCounted()
    {
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 2);
        _db.SetStageProgress(stages[0], _team, isCompleted: true);
        _db.SetStageProgress(stages[1], _team, isCompleted: false);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(50, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Тестирование, основанное на потоках данных: учитывается прогресс только своей команды")]
    public async Task GetTeamTaskProgress_OtherTeamCompletedStages_DoesNotAffectProgress()
    {
        var otherTeam = _db.AddTeam(_subject, _teacher, "Другая команда");
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 2);
        _db.CompleteStages(stages, otherTeam, count: 2);

        var json = await GetTeamTaskProgressJson(task.Id, _team.Id);

        Assert.Equal(0, json.GetProperty("Progress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Классы плохих данных: несуществующая задача")]
    public async Task GetTeamTaskProgress_UnknownTask_ReturnsNotFound()
    {
        var result = await _service.GetTeamTaskProgressAsync(Guid.NewGuid(), _team.Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    [Trait("Technique", "Классы плохих данных: команда из другого предмета")]
    public async Task GetTeamTaskProgress_TeamFromAnotherSubject_ReturnsNotFound()
    {
        var anotherSubject = _db.AddSubject(_teacher);
        var foreignTeam = _db.AddTeam(anotherSubject, _teacher, "Чужая команда");
        var task = _db.AddTask(_project);

        var result = await _service.GetTeamTaskProgressAsync(task.Id, foreignTeam.Id);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    // ---------- GetTeamProjectProgressAsync: прогресс по задачам проекта и общий ----------

    [Fact]
    [Trait("Technique", "Структурированное базисное тестирование: обе ветви условия total > 0 в одном вызове")]
    public async Task GetTeamProjectProgress_TasksWithAndWithoutStages_ProgressPerTaskAndAverage()
    {
        var taskWithStages = _db.AddTask(_project, "С этапами");
        var stages = _db.AddStages(taskWithStages, 2);
        _db.CompleteStages(stages, _team, count: 1);
        var taskWithoutStages = _db.AddTask(_project, "Без этапов");

        var json = ReadOk(await _service.GetTeamProjectProgressAsync(_project.Id, _team.Id));

        var progressByTaskId = json.GetProperty("Tasks").EnumerateArray().ToDictionary(
            t => t.GetProperty("Task").GetProperty("Id").GetGuid(),
            t => t.GetProperty("Progress").GetDouble());
        Assert.Equal(50, progressByTaskId[taskWithStages.Id], Precision);
        Assert.Equal(0, progressByTaskId[taskWithoutStages.Id], Precision);
        Assert.Equal(25, json.GetProperty("OverallProgress").GetDouble(), Precision);
    }

    [Fact]
    [Trait("Technique", "Анализ граничных условий: в проекте нет задач")]
    public async Task GetTeamProjectProgress_ProjectWithoutTasks_OverallProgressIsZero()
    {
        var json = ReadOk(await _service.GetTeamProjectProgressAsync(_project.Id, _team.Id));

        Assert.Empty(json.GetProperty("Tasks").EnumerateArray());
        Assert.Equal(0, json.GetProperty("OverallProgress").GetDouble(), Precision);
    }

    // ---------- GetTaskAsync и GetProjectTasksAsync: прогресс всех команд предмета ----------

    [Fact]
    [Trait("Technique", "Разбиение на классы эквивалентности: команда с полным и команда с нулевым прогрессом")]
    public async Task GetTask_TwoTeams_EachTeamGetsOwnProgress()
    {
        var lazyTeam = _db.AddTeam(_subject, _teacher, "Отстающая команда");
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 2);
        _db.CompleteStages(stages, _team, count: 2);

        var json = ReadOk(await _service.GetTaskAsync(task.Id));

        var progressByTeam = ReadTeamProgress(json);
        Assert.Equal(100, progressByTeam[_team.Id], Precision);
        Assert.Equal(0, progressByTeam[lazyTeam.Id], Precision);
    }

    [Fact]
    [Trait("Technique", "Тесты, облегчающие проверку вручную: 3 из 4 = 75 % в списке задач проекта")]
    public async Task GetProjectTasks_ThreeOfFourStagesCompleted_ProgressIsSeventyFive()
    {
        var task = _db.AddTask(_project);
        var stages = _db.AddStages(task, 4);
        _db.CompleteStages(stages, _team, count: 3);

        var json = ReadOk(await _service.GetProjectTasksAsync(_project.Id));

        var onlyTask = Assert.Single(json.EnumerateArray());
        Assert.Equal(75, ReadTeamProgress(onlyTask)[_team.Id], Precision);
    }

    // ---------- TeamProgressDto.Progress: вычисляемое свойство DTO ----------

    [Theory]
    [Trait("Technique", "Анализ граничных условий для DTO: 0 этапов, середина, все этапы")]
    [InlineData(0, 0, 0)]
    [InlineData(1, 2, 50)]
    [InlineData(2, 2, 100)]
    public void TeamProgressDto_Progress_IsPercentOfCompletedStages(int completed, int total, double expected)
    {
        var dto = new TeamProgressDto { CompletedStageCount = completed, TotalStageCount = total };

        Assert.Equal(expected, dto.Progress, Precision);
    }

    // ---------- вспомогательные методы ----------

    private async Task<JsonElement> GetTeamTaskProgressJson(Guid taskId, Guid teamId) =>
        ReadOk(await _service.GetTeamTaskProgressAsync(taskId, teamId));

    private static JsonElement ReadOk(IActionResult result) => ActionResultReader.ReadOk(result);

    private static Dictionary<Guid, double> ReadTeamProgress(JsonElement task) =>
        task.GetProperty("TeamProgress").EnumerateArray().ToDictionary(
            tp => tp.GetProperty("TeamId").GetGuid(),
            tp => tp.GetProperty("Progress").GetDouble());
}
