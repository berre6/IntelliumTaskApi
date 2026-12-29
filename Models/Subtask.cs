
namespace IntelliumTaskApi.Models;

// Bir göreve bağlı alt görevi temsil eder.
public class Subtask
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    // Alt görevin bağlı olduğu ana görevin Id değeri.
    public int TaskItemId { get; set; }

    // EF Core'un ana görevle kuracağı ilişki.
    public TaskItem TaskItem { get; set; } = null!;

    // Alt görevin tamamlanıp tamamlanmadığını belirtir.
    public bool IsCompleted { get; set; } = false;
}
