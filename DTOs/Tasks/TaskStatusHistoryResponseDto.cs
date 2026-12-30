
using IntelliumTaskApi.Models;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.DTOs.Tasks;

// Bir görevde gerçekleşen durum değişikliğinin API yanıtını temsil eder.
public class TaskStatusHistoryResponseDto
{
    public int Id { get; set; }

    public int ChangedByUserId { get; set; }

    public string ChangedByUsername { get; set; } = string.Empty;

    public TaskStatus FromStatus { get; set; }

    public TaskStatus ToStatus { get; set; }

    public DateTime ChangedAt { get; set; }
}
