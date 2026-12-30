
using IntelliumTaskApi.Data;
using IntelliumTaskApi.DTOs.Common;
using IntelliumTaskApi.DTOs.Tasks;
using IntelliumTaskApi.DTOs.Subtasks;
using IntelliumTaskApi.DTOs.Reports;
using IntelliumTaskApi.Models;
using Microsoft.EntityFrameworkCore;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public TaskService(
        AppDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto)
    {
        var assignedUser = await _dbContext.Users
            .FirstOrDefaultAsync(user => user.Id == dto.AssignedUserId);

        if (assignedUser is null)
        {
            throw new ArgumentException(
                "The assigned user does not exist.");
        }

        var task = new TaskItem
        {
            Title = dto.Title.Trim(),
            AssignedUserId = assignedUser.Id,
            Priority = dto.Priority,
            DueDate = dto.DueDate!.Value,
            Status = TaskStatus.ToDo,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Tasks.Add(task);

        await _dbContext.SaveChangesAsync();

        return new TaskResponseDto
        {
            Id = task.Id,
            Title = task.Title,
            AssignedUserId = task.AssignedUserId,
            AssignedUsername = assignedUser.Username,
            Priority = task.Priority,
            DueDate = task.DueDate,
            Status = task.Status,
            CreatedAt = task.CreatedAt
        };
    }

    public async Task<PagedResultDto<TaskResponseDto>> GetTasksAsync(
        TaskListQueryDto query)
    {
        if (query.Page < 1)
        {
            throw new ArgumentException(
                "Page must be greater than or equal to 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ArgumentException(
                "PageSize must be between 1 and 100.");
        }

        var tasksQuery = _dbContext.Tasks.AsQueryable();

        if (query.Status.HasValue)
        {
            tasksQuery = tasksQuery.Where(
                task => task.Status == query.Status.Value);
        }

        if (query.AssignedUserId.HasValue)
        {
            tasksQuery = tasksQuery.Where(
                task => task.AssignedUserId == query.AssignedUserId.Value);
        }

        var totalCount = await tasksQuery.CountAsync();

        var tasks = await tasksQuery
            .OrderByDescending(task => task.CreatedAt)
            .ThenByDescending(task => task.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(task => new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                AssignedUserId = task.AssignedUserId,
                AssignedUsername = task.AssignedUser.Username,
                Priority = task.Priority,
                DueDate = task.DueDate,
                Status = task.Status,
                CreatedAt = task.CreatedAt
            })
            .ToListAsync();

        return new PagedResultDto<TaskResponseDto>
        {
            Items = tasks,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TaskResponseDto?> GetTaskByIdAsync(int taskId)
    {
        var task = await _dbContext.Tasks
            .Where(task => task.Id == taskId)
            .Select(task => new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                AssignedUserId = task.AssignedUserId,
                AssignedUsername = task.AssignedUser.Username,
                Priority = task.Priority,
                DueDate = task.DueDate,
                Status = task.Status,
                CreatedAt = task.CreatedAt
            })
            .FirstOrDefaultAsync();

        return task;
    }

    public async Task<TaskResponseDto?> UpdateTaskAsync(
        int taskId,
        UpdateTaskDto dto)
    {
        var task = await _dbContext.Tasks
            .FirstOrDefaultAsync(task => task.Id == taskId);

        if (task is null)
        {
            return null;
        }

        var assignedUser = await _dbContext.Users
            .FirstOrDefaultAsync(user => user.Id == dto.AssignedUserId);

        if (assignedUser is null)
        {
            throw new ArgumentException(
                "The assigned user does not exist.");
        }

        if (task.Status == TaskStatus.InProgress &&
            task.AssignedUserId != assignedUser.Id)
        {
            var inProgressTaskCount = await _dbContext.Tasks
                .CountAsync(existingTask =>
                    existingTask.AssignedUserId == assignedUser.Id &&
                    existingTask.Status == TaskStatus.InProgress);

            if (inProgressTaskCount >= 3)
            {
                throw new ArgumentException(
                    "The assigned user already has 3 tasks in progress.");
            }
        }

        task.Title = dto.Title.Trim();
        task.AssignedUserId = assignedUser.Id;
        task.Priority = dto.Priority;
        task.DueDate = dto.DueDate!.Value;

        await _dbContext.SaveChangesAsync();

        return new TaskResponseDto
        {
            Id = task.Id,
            Title = task.Title,
            AssignedUserId = task.AssignedUserId,
            AssignedUsername = assignedUser.Username,
            Priority = task.Priority,
            DueDate = task.DueDate,
            Status = task.Status,
            CreatedAt = task.CreatedAt
        };
    }

    public async Task<bool> DeleteTaskAsync(int taskId)
    {
        var task = await _dbContext.Tasks
            .FirstOrDefaultAsync(task => task.Id == taskId);

        if (task is null)
        {
            return false;
        }

        _dbContext.Tasks.Remove(task);

        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<bool> ChangeTaskStatusAsync(
        int taskId,
        ChangeTaskStatusDto dto)
    {
        var task = await _dbContext.Tasks
            .FirstOrDefaultAsync(task => task.Id == taskId);

        if (task is null)
        {
            return false;
        }

        var currentUser = _currentUserService.User;

        if (currentUser.Role != UserRole.Admin &&
            task.AssignedUserId != currentUser.Id)
        {
            throw new UnauthorizedAccessException(
                "Only the assigned user or an admin can change task status.");
        }

        if (!dto.NewStatus.HasValue ||
            !Enum.IsDefined(typeof(TaskStatus), dto.NewStatus.Value))
        {
            throw new ArgumentException(
                "The requested task status is invalid.");
        }

        var newStatus = dto.NewStatus.Value;

        if ((int)newStatus != (int)task.Status + 1)
        {
            throw new ArgumentException(
                "A task can only move one status step forward.");
        }

        if (newStatus == TaskStatus.Done)
        {
            var hasIncompleteSubtasks = await _dbContext.Subtasks
                .AnyAsync(subtask =>
                    subtask.TaskItemId == taskId &&
                    !subtask.IsCompleted);

            if (hasIncompleteSubtasks)
            {
                throw new ArgumentException(
                    "A task cannot be completed while it has incomplete subtasks.");
            }
        }

        if (newStatus == TaskStatus.InProgress)
        {
            var inProgressTaskCount = await _dbContext.Tasks
                .CountAsync(existingTask =>
                    existingTask.AssignedUserId == task.AssignedUserId &&
                    existingTask.Status == TaskStatus.InProgress);

            if (inProgressTaskCount >= 3)
            {
                throw new ArgumentException(
                    "A user cannot have more than 3 tasks in progress.");
            }
        }

        var previousStatus = task.Status;

        task.Status = newStatus;

        var history = new TaskStatusHistory
        {
            TaskItemId = task.Id,
            ChangedByUserId = currentUser.Id,
            FromStatus = previousStatus,
            ToStatus = newStatus,
            ChangedAt = DateTime.UtcNow
        };

        _dbContext.TaskStatusHistories.Add(history);

        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<List<TaskStatusHistoryResponseDto>?> GetTaskStatusHistoryAsync(
        int taskId)
    {
        var taskExists = await _dbContext.Tasks
            .AnyAsync(task => task.Id == taskId);

        if (!taskExists)
        {
            return null;
        }

        return await _dbContext.TaskStatusHistories
            .Where(history => history.TaskItemId == taskId)
            .OrderBy(history => history.ChangedAt)
            .ThenBy(history => history.Id)
            .Select(history => new TaskStatusHistoryResponseDto
            {
                Id = history.Id,
                ChangedByUserId = history.ChangedByUserId,
                ChangedByUsername = history.ChangedByUser.Username,
                FromStatus = history.FromStatus,
                ToStatus = history.ToStatus,
                ChangedAt = history.ChangedAt
            })
            .ToListAsync();
    }

    public async Task<SubtaskResponseDto?> CreateSubtaskAsync(
        int taskId,
        CreateSubtaskDto dto)
    {
        var taskExists = await _dbContext.Tasks
            .AnyAsync(task => task.Id == taskId);

        if (!taskExists)
        {
            return null;
        }

        var subtask = new Subtask
        {
            Title = dto.Title.Trim(),
            TaskItemId = taskId,
            IsCompleted = false
        };

        _dbContext.Subtasks.Add(subtask);

        await _dbContext.SaveChangesAsync();

        return new SubtaskResponseDto
        {
            Id = subtask.Id,
            Title = subtask.Title,
            IsCompleted = subtask.IsCompleted
        };
    }

    public async Task<List<SubtaskResponseDto>?> GetSubtasksAsync(
        int taskId)
    {
        var taskExists = await _dbContext.Tasks
            .AnyAsync(task => task.Id == taskId);

        if (!taskExists)
        {
            return null;
        }

        return await _dbContext.Subtasks
            .Where(subtask => subtask.TaskItemId == taskId)
            .OrderBy(subtask => subtask.Id)
            .Select(subtask => new SubtaskResponseDto
            {
                Id = subtask.Id,
                Title = subtask.Title,
                IsCompleted = subtask.IsCompleted
            })
            .ToListAsync();
    }

    public async Task<bool> CompleteSubtaskAsync(
        int taskId,
        int subtaskId)
    {
        var subtask = await _dbContext.Subtasks
            .FirstOrDefaultAsync(subtask =>
                subtask.Id == subtaskId &&
                subtask.TaskItemId == taskId);

        if (subtask is null)
        {
            return false;
        }

        subtask.IsCompleted = true;

        await _dbContext.SaveChangesAsync();

        return true;
    }

    public async Task<List<WorkloadReportDto>> GetWorkloadReportAsync()
    {
        var now = DateTime.UtcNow;
        var thirtyDaysAgo = now.AddDays(-30);

        // Tüm kullanıcıları alıyoruz.
        // Böylece hiç görevi olmayan kullanıcılar da rapora girer.
        var users = await _dbContext.Users
            .OrderBy(user => user.Id)
            .Select(user => new
            {
                user.Id,
                user.Username
            })
            .ToListAsync();

        // Kullanıcıların açık görev sayılarını hesaplıyoruz.
        var openTaskCounts = await _dbContext.Tasks
            .Where(task =>
                task.Status == TaskStatus.ToDo ||
                task.Status == TaskStatus.InProgress)
            .GroupBy(task => task.AssignedUserId)
            .Select(group => new
            {
                UserId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.UserId,
                item => item.Count);

        // Son tarihi geçmiş ve Done olmayan görevleri sayıyoruz.
        var overdueTaskCounts = await _dbContext.Tasks
            .Where(task =>
                task.DueDate < now &&
                task.Status != TaskStatus.Done)
            .GroupBy(task => task.AssignedUserId)
            .Select(group => new
            {
                UserId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.UserId,
                item => item.Count);

        // Son 30 günde Done durumuna geçmiş görevleri buluyoruz.
        // Her görev için önceki InProgress zamanını geçmiş kayıtlardan alıyoruz.
        var completedTasks = await (
            from doneHistory in _dbContext.TaskStatusHistories
            join task in _dbContext.Tasks
                on doneHistory.TaskItemId equals task.Id
            where doneHistory.ToStatus == TaskStatus.Done &&
                  doneHistory.ChangedAt >= thirtyDaysAgo
            let startedAt = _dbContext.TaskStatusHistories
                .Where(startHistory =>
                    startHistory.TaskItemId == doneHistory.TaskItemId &&
                    startHistory.ToStatus == TaskStatus.InProgress &&
                    startHistory.ChangedAt <= doneHistory.ChangedAt)
                .Select(startHistory =>
                    (DateTime?)startHistory.ChangedAt)
                .Max()
            where startedAt.HasValue
            select new
            {
                task.AssignedUserId,
                StartedAt = startedAt.Value,
                CompletedAt = doneHistory.ChangedAt
            })
            .ToListAsync();

        // Süreleri uygulama tarafında saat cinsinden hesaplıyoruz.
        var averageCompletionTimes = completedTasks
            .GroupBy(task => task.AssignedUserId)
            .ToDictionary(
                group => group.Key,
                group => (double?)group.Average(task =>
                    (task.CompletedAt - task.StartedAt).TotalHours));

        // Kullanıcı listesini temel aldığımız için sıfır görevli
        // kullanıcıların rapor kayıtları da oluşturulur.
        var report = users
            .Select(user => new WorkloadReportDto
            {
                UserId = user.Id,
                Username = user.Username,
                OpenTasks = openTaskCounts.GetValueOrDefault(user.Id),
                OverdueTasks = overdueTaskCounts.GetValueOrDefault(user.Id),
                AverageCompletionTimeHours =
                    averageCompletionTimes.GetValueOrDefault(user.Id)
            })
            .ToList();

        return report;
    }
}
