
using IntelliumTaskApi.DTOs.Common;
using IntelliumTaskApi.DTOs.Tasks;
using IntelliumTaskApi.DTOs.Subtasks;
using IntelliumTaskApi.DTOs.Reports;

namespace IntelliumTaskApi.Services;

public interface ITaskService
{
    Task<TaskResponseDto> CreateTaskAsync(CreateTaskDto dto);
    Task<PagedResultDto<TaskResponseDto>> GetTasksAsync(TaskListQueryDto query);
    Task<TaskResponseDto?> GetTaskByIdAsync(int taskId);
    Task<TaskResponseDto?> UpdateTaskAsync(int taskId, UpdateTaskDto dto);
    Task<bool> DeleteTaskAsync(int taskId);
    Task<bool> ChangeTaskStatusAsync(int taskId, ChangeTaskStatusDto dto);
    Task<List<TaskStatusHistoryResponseDto>?> GetTaskStatusHistoryAsync(int taskId);
    Task<SubtaskResponseDto?> CreateSubtaskAsync(int taskId, CreateSubtaskDto dto);
    Task<List<SubtaskResponseDto>?> GetSubtasksAsync(int taskId);
    Task<bool> CompleteSubtaskAsync(int taskId, int subtaskId);

    // Tüm kullanıcıların iş yükü raporunu oluşturur.
    Task<List<WorkloadReportDto>> GetWorkloadReportAsync();
}
