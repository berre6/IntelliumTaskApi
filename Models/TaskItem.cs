
namespace IntelliumTaskApi.Models;

// Görevin durumunu belirtir.
public enum TaskStatus
{
    ToDo,
    InProgress,
    Done
}

// Görevin önceliğini belirtir.
public enum TaskPriority
{
    Low,
    Medium,
    High
}

// Veritabanındaki bir görevi temsil eder.
public class TaskItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    // Görevin atandığı kullanıcının Id değeri.
    public int AssignedUserId { get; set; }

    // EF Core'un atanan kullanıcıyla kuracağı ilişki.
    public User AssignedUser { get; set; } = null!;

    public TaskPriority Priority { get; set; }

    public DateTime DueDate { get; set; }

    // Yeni görevler oluşturulurken ToDo olacak.
    public TaskStatus Status { get; set; } = TaskStatus.ToDo;

    // Görevin oluşturulma zamanı.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Bu göreve bağlı alt görevler.
    public ICollection<Subtask> Subtasks { get; set; } = new List<Subtask>();

    // Bu görevin durum değişikliği kayıtları.
    public ICollection<TaskStatusHistory> StatusHistories { get; set; } = new List<TaskStatusHistory>();
}


