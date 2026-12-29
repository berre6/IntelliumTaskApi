
namespace IntelliumTaskApi.Models;

// Bir görevin durum değişikliğini temsil eder.
public class TaskStatusHistory
{
    public int Id { get; set; }

    // Durumu değişen görevin Id değeri.
    public int TaskItemId { get; set; }

    public TaskItem TaskItem { get; set; } = null!;

    // Değişikliği yapan kullanıcının Id değeri.
    public int ChangedByUserId { get; set; }

    // EF Core'un değişikliği yapan kullanıcıyla kuracağı ilişki.
    public User ChangedByUser { get; set; } = null!;

    // Değişiklikten önceki durum.
    public TaskStatus FromStatus { get; set; }

    // Değişiklikten sonraki durum.
    public TaskStatus ToStatus { get; set; }

    // Değişikliğin gerçekleştiği zaman.
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
