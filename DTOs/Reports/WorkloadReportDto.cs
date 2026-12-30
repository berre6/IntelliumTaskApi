
namespace IntelliumTaskApi.DTOs.Reports;

// Bir kullanıcının iş yükü raporunu temsil eder.
public class WorkloadReportDto
{
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    // ToDo + InProgress görevlerinin sayısı.
    public int OpenTasks { get; set; }

    // Son tarihi geçmiş ve henüz tamamlanmamış görevlerin sayısı.
    public int OverdueTasks { get; set; }

    // Son 30 günde tamamlanan görevlerin ortalama tamamlanma süresi (saat).
    // Tamamlanmış görev yoksa null olur.
    public double? AverageCompletionTimeHours { get; set; }
}
