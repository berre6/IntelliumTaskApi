
using IntelliumTaskApi.Data;
using IntelliumTaskApi.DTOs.Tasks;
using IntelliumTaskApi.Models;
using IntelliumTaskApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.Tests;

public class TaskServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _dbContext;

    public TaskServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new AppDbContext(options);

        _dbContext.Database.EnsureCreated();

        _dbContext.Users.AddRange(
            new User
            {
                Id = 1,
                Username = "Ayşe",
                Role = UserRole.Admin
            },
            new User
            {
                Id = 2,
                Username = "Mehmet",
                Role = UserRole.Member
            },
            new User
            {
                Id = 3,
                Username = "Zeynep",
                Role = UserRole.Member
            },
            new User
            {
                Id = 4,
                Username = "Can",
                Role = UserRole.Member
            });

        _dbContext.SaveChanges();
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldUpdateStatusAndCreateHistory()
    {
        var task = CreateTask(TaskStatus.ToDo);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        var result = await service.ChangeTaskStatusAsync(task.Id, dto);

        var updatedTask = await _dbContext.Tasks
            .FirstAsync(existingTask => existingTask.Id == task.Id);

        var history = await _dbContext.TaskStatusHistories
            .FirstOrDefaultAsync();

        Assert.True(result);
        Assert.Equal(TaskStatus.InProgress, updatedTask.Status);

        Assert.NotNull(history);
        Assert.Equal(TaskStatus.ToDo, history.FromStatus);
        Assert.Equal(TaskStatus.InProgress, history.ToStatus);
        Assert.Equal(2, history.ChangedByUserId);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldAllowAdminToChangeAnotherUsersTask()
    {
        var task = CreateTask(TaskStatus.ToDo);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        // Ayşe yönetici; görev Mehmet'e atanmış.
        var service = CreateTaskService(1);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        var result = await service.ChangeTaskStatusAsync(task.Id, dto);

        var history = await _dbContext.TaskStatusHistories
            .FirstOrDefaultAsync();

        Assert.True(result);
        Assert.Equal(TaskStatus.InProgress, task.Status);

        Assert.NotNull(history);
        Assert.Equal(1, history.ChangedByUserId);
        Assert.Equal(TaskStatus.ToDo, history.FromStatus);
        Assert.Equal(TaskStatus.InProgress, history.ToStatus);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectCompletionWithIncompleteSubtasks()
    {
        var task = CreateTask(TaskStatus.InProgress);

        task.Subtasks.Add(new Subtask
        {
            Title = "Tamamlanmamış alt görev",
            IsCompleted = false
        });

        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.Done
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.InProgress, task.Status);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectFourthInProgressTask()
    {
        var activeTasks = new[]
        {
            CreateTask(TaskStatus.InProgress),
            CreateTask(TaskStatus.InProgress),
            CreateTask(TaskStatus.InProgress)
        };

        var newTask = CreateTask(TaskStatus.ToDo);

        _dbContext.Tasks.AddRange(activeTasks);
        _dbContext.Tasks.Add(newTask);

        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(newTask.Id, dto));

        Assert.Equal(TaskStatus.ToDo, newTask.Status);
    }

    [Fact]
    public async Task UpdateTaskAsync_ShouldRejectAssignmentToUserWithThreeInProgressTasks()
    {
        var activeTasks = new[]
        {
            CreateTask(TaskStatus.InProgress),
            CreateTask(TaskStatus.InProgress),
            CreateTask(TaskStatus.InProgress)
        };

        // Zeynep'e atanmış ve zaten InProgress durumunda olan görev.
        var taskToReassign = CreateTask(TaskStatus.InProgress);
        taskToReassign.AssignedUserId = 3;

        _dbContext.Tasks.AddRange(activeTasks);
        _dbContext.Tasks.Add(taskToReassign);

        await _dbContext.SaveChangesAsync();

        // Can görev güncelleme isteğini gönderiyor.
        var service = CreateTaskService(4);

        var dto = new UpdateTaskDto
        {
            Title = "Yeniden atanmak istenen görev",
            AssignedUserId = 2,
            Priority = TaskPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(5)
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.UpdateTaskAsync(taskToReassign.Id, dto));

        // Atama işlemi başarısız olduğundan görev Zeynep'te kalmalı.
        Assert.Equal(3, taskToReassign.AssignedUserId);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectUnauthorizedUser()
    {
        var task = CreateTask(TaskStatus.ToDo);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(3);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.ToDo, task.Status);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectBackwardTransition()
    {
        var task = CreateTask(TaskStatus.InProgress);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.ToDo
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.InProgress, task.Status);
    }

    [Fact]
    public async Task GetWorkloadReportAsync_ShouldIncludeUsersWithoutTasks()
    {
        var service = CreateTaskService(1);

        var report = await service.GetWorkloadReportAsync();

        Assert.Equal(4, report.Count);

        var userWithoutTasks = report
            .Single(item => item.UserId == 4);

        Assert.Equal("Can", userWithoutTasks.Username);
        Assert.Equal(0, userWithoutTasks.OpenTasks);
        Assert.Equal(0, userWithoutTasks.OverdueTasks);
        Assert.Null(userWithoutTasks.AverageCompletionTimeHours);
    }

    [Fact]
    public async Task GetWorkloadReportAsync_ShouldCalculateOpenAndOverdueTasks()
    {
        var todoTask = CreateTask(TaskStatus.ToDo);

        var inProgressTask = CreateTask(TaskStatus.InProgress);
        inProgressTask.DueDate = DateTime.UtcNow.AddDays(-1);

        var doneTask = CreateTask(TaskStatus.Done);
        doneTask.DueDate = DateTime.UtcNow.AddDays(-2);

        _dbContext.Tasks.AddRange(
            todoTask,
            inProgressTask,
            doneTask);

        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(1);

        var report = await service.GetWorkloadReportAsync();

        var userReport = report
            .Single(item => item.UserId == 2);

        Assert.Equal(2, userReport.OpenTasks);
        Assert.Equal(1, userReport.OverdueTasks);
    }

    [Fact]
    public async Task GetWorkloadReportAsync_ShouldCalculateAverageCompletionTime()
    {
        var startedAt = DateTime.UtcNow.AddDays(-2);
        var completedAt = startedAt.AddHours(24);

        var task = CreateTask(TaskStatus.Done);
        _dbContext.Tasks.Add(task);

        await _dbContext.SaveChangesAsync();

        _dbContext.TaskStatusHistories.AddRange(
            new TaskStatusHistory
            {
                TaskItemId = task.Id,
                ChangedByUserId = 2,
                FromStatus = TaskStatus.ToDo,
                ToStatus = TaskStatus.InProgress,
                ChangedAt = startedAt
            },
            new TaskStatusHistory
            {
                TaskItemId = task.Id,
                ChangedByUserId = 2,
                FromStatus = TaskStatus.InProgress,
                ToStatus = TaskStatus.Done,
                ChangedAt = completedAt
            });

        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(1);

        var report = await service.GetWorkloadReportAsync();

        var userReport = report
            .Single(item => item.UserId == 2);

        Assert.NotNull(userReport.AverageCompletionTimeHours);
        Assert.Equal(
            24d,
            userReport.AverageCompletionTimeHours.Value,
            5);
    }

    [Fact]
    public async Task GetTaskStatusHistoryAsync_ShouldReturnHistoryWithUsername()
    {
        var task = CreateTask(TaskStatus.InProgress);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var changedAt = DateTime.UtcNow;

        _dbContext.TaskStatusHistories.Add(
            new TaskStatusHistory
            {
                TaskItemId = task.Id,
                ChangedByUserId = 2,
                FromStatus = TaskStatus.ToDo,
                ToStatus = TaskStatus.InProgress,
                ChangedAt = changedAt
            });

        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(1);

        var history = await service.GetTaskStatusHistoryAsync(task.Id);

        Assert.NotNull(history);
        Assert.Single(history);

        var record = history[0];

        Assert.Equal(2, record.ChangedByUserId);
        Assert.Equal("Mehmet", record.ChangedByUsername);
        Assert.Equal(TaskStatus.ToDo, record.FromStatus);
        Assert.Equal(TaskStatus.InProgress, record.ToStatus);
        Assert.Equal(changedAt, record.ChangedAt);
    }

    [Fact]
    public async Task GetTaskStatusHistoryAsync_ShouldReturnEmptyListWhenHistoryDoesNotExist()
    {
        var task = CreateTask(TaskStatus.InProgress);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(1);

        var history = await service.GetTaskStatusHistoryAsync(task.Id);

        Assert.NotNull(history);
        Assert.Empty(history);
    }

    [Fact]
    public async Task GetTaskStatusHistoryAsync_ShouldReturnNullWhenTaskDoesNotExist()
    {
        var service = CreateTaskService(1);

        var history = await service.GetTaskStatusHistoryAsync(999);

        Assert.Null(history);
    }

    private TaskService CreateTaskService(int currentUserId)
    {
        var currentUser = _dbContext.Users
            .First(user => user.Id == currentUserId);

        var currentUserService = new TestCurrentUserService(currentUser);

        return new TaskService(_dbContext, currentUserService);
    }

    private static TaskItem CreateTask(TaskStatus status)
    {
        return new TaskItem
        {
            Title = "Test görevi",
            AssignedUserId = 2,
            Priority = TaskPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(7),
            Status = status
        };
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private class TestCurrentUserService : ICurrentUserService
    {
        public User User { get; }

        public TestCurrentUserService(User user)
        {
            User = user;
        }
    }
}
