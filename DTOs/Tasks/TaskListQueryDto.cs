using IntelliumTaskApi.Models;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.DTOs.Tasks;

public class TaskListQueryDto
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public TaskStatus? Status { get; set; }

    public int? AssignedUserId { get; set; }
}