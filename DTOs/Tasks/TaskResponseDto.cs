
using IntelliumTaskApi.Models;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.DTOs.Tasks;

public class TaskResponseDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int AssignedUserId { get; set; }

    public string AssignedUsername { get; set; } = string.Empty;

    public TaskPriority Priority { get; set; }

    public DateTime DueDate { get; set; }

    public TaskStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}
