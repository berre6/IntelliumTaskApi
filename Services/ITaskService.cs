
using IntelliumTaskApi.DTOs.Common;
using IntelliumTaskApi.DTOs.Tasks;

namespace IntelliumTaskApi.Services;

public interface ITaskService
{
    Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto);

    Task<PagedResultDto<TaskResponseDto>> GetTasksAsync(
        TaskListQueryDto query);

    Task<TaskResponseDto?> GetTaskByIdAsync(int taskId);

    Task<TaskResponseDto?> UpdateTaskAsync(
        int taskId,
        UpdateTaskDto dto);

    Task<bool> DeleteTaskAsync(int taskId);

    Task<bool> ChangeTaskStatusAsync(
        int taskId,
        ChangeTaskStatusDto dto);
}
