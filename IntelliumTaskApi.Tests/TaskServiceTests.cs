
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
                Id = 2,
                Username = "Mehmet",
                Role = UserRole.Member
            },
            new User
            {
                Id = 3,
                Username = "Zeynep",
                Role = UserRole.Member
            });

        _dbContext.SaveChanges();
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldUpdateStatusAndCreateHistory()
    {
        // Arrange
        var task = CreateTask(TaskStatus.ToDo);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        // Act
        var result = await service.ChangeTaskStatusAsync(task.Id, dto);

        // Assert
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
    public async Task ChangeTaskStatusAsync_ShouldRejectCompletionWithIncompleteSubtasks()
    {
        // Arrange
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

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.InProgress, task.Status);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectFourthInProgressTask()
    {
        // Arrange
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

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(newTask.Id, dto));

        Assert.Equal(TaskStatus.ToDo, newTask.Status);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectUnauthorizedUser()
    {
        // Arrange
        var task = CreateTask(TaskStatus.ToDo);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        // Görev Mehmet'e ait, isteği Zeynep gönderiyor.
        var service = CreateTaskService(3);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.InProgress
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.ToDo, task.Status);
    }

    [Fact]
    public async Task ChangeTaskStatusAsync_ShouldRejectBackwardTransition()
    {
        // Arrange
        var task = CreateTask(TaskStatus.InProgress);
        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync();

        var service = CreateTaskService(2);

        var dto = new ChangeTaskStatusDto
        {
            NewStatus = TaskStatus.ToDo
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ChangeTaskStatusAsync(task.Id, dto));

        Assert.Equal(TaskStatus.InProgress, task.Status);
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
