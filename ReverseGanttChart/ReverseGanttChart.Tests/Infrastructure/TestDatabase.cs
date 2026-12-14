using Microsoft.EntityFrameworkCore;
using ReverseGanttChart.Data;
using ReverseGanttChart.Models;
using ReverseGanttChart.Models.Project;
using ReverseGanttChart.Models.Project.ReverseGanttChart.Models.Project;
using ReverseGanttChart.Models.Team;

namespace ReverseGanttChart.Tests.Infrastructure;

/// <summary>
/// Создаёт изолированную базу EF Core InMemory для одного теста
/// и даёт короткие методы для наполнения её данными.
/// Каждый экземпляр получает собственное имя базы, поэтому тесты не влияют друг на друга.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    public ApplicationDbContext Context { get; }

    public TestDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Context = new ApplicationDbContext(options);
    }

    public User AddUser(string fullName = "Тестовый Пользователь")
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName,
            Email = $"{Guid.NewGuid():N}@test.local",
            PasswordHash = "hash"
        };
        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public Subject AddSubject(User creator)
    {
        var subject = new Subject
        {
            Id = Guid.NewGuid(),
            Name = "Предмет",
            Description = "Описание предмета",
            Color = "blue",
            CreatedById = creator.Id
        };
        Context.Subjects.Add(subject);
        Context.SaveChanges();
        return subject;
    }

    public Team AddTeam(Subject subject, User creator, string name = "Команда")
    {
        var team = new Team
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = "Описание команды",
            SubjectId = subject.Id,
            CreatedById = creator.Id
        };
        Context.Teams.Add(team);
        Context.SaveChanges();
        return team;
    }

    public Project AddProject(Subject subject, User creator)
    {
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = "Проект",
            Description = "Описание проекта",
            StartDate = DateTime.UtcNow,
            EndDate = DateTime.UtcNow.AddDays(30),
            SubjectId = subject.Id,
            CreatedById = creator.Id
        };
        Context.Projects.Add(project);
        Context.SaveChanges();
        return project;
    }

    public ProjectTask AddTask(Project project, string name = "Задача")
    {
        var task = new ProjectTask
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = "Описание задачи",
            DueDate = DateTime.UtcNow.AddDays(7),
            ProjectId = project.Id
        };
        Context.ProjectTasks.Add(task);
        Context.SaveChanges();
        return task;
    }

    /// <summary>Добавляет к задаче указанное количество этапов.</summary>
    public List<TaskStage> AddStages(ProjectTask task, int count)
    {
        var stages = Enumerable.Range(1, count)
            .Select(i => new TaskStage
            {
                Id = Guid.NewGuid(),
                Name = $"Этап {i}",
                Description = $"Описание этапа {i}",
                TaskId = task.Id
            })
            .ToList();
        Context.TaskStages.AddRange(stages);
        Context.SaveChanges();
        return stages;
    }

    /// <summary>Создаёт запись о прогрессе команды по этапу.</summary>
    public void SetStageProgress(TaskStage stage, Team team, bool isCompleted)
    {
        Context.TeamStageProgress.Add(new TeamStageProgress
        {
            Id = Guid.NewGuid(),
            StageId = stage.Id,
            TeamId = team.Id,
            IsCompleted = isCompleted,
            CompletedAt = isCompleted ? DateTime.UtcNow : null
        });
        Context.SaveChanges();
    }

    /// <summary>Отмечает первые <paramref name="count"/> этапов как выполненные командой.</summary>
    public void CompleteStages(IEnumerable<TaskStage> stages, Team team, int count)
    {
        foreach (var stage in stages.Take(count))
            SetStageProgress(stage, team, isCompleted: true);
    }

    public void Dispose() => Context.Dispose();
}
