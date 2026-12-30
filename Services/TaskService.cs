
using IntelliumTaskApi.Data;
using IntelliumTaskApi.DTOs.Common;
using IntelliumTaskApi.DTOs.Tasks;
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
}
