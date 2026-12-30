using System.Diagnostics;
using IntelliumTaskApi.Data;
using IntelliumTaskApi.Models;
using IntelliumTaskApi.Services;
using Microsoft.EntityFrameworkCore;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

var projectDirectory = Path.GetFullPath(
    Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));

var databasePath = Path.Combine(
    projectDirectory,
    "performance-test.db");

if (File.Exists(databasePath))
{
    File.Delete(databasePath);
}

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite($"Data Source={databasePath}")
    .Options;

await using var dbContext = new AppDbContext(options);

await dbContext.Database.EnsureCreatedAsync();
DbInitializer.Seed(dbContext);

var random = new Random(42);
var now = DateTime.UtcNow;

var tasks = new List<TaskItem>();

var historyDates =
    new Dictionary<TaskItem, (DateTime? StartedAt, DateTime? CompletedAt)>();

const int todoCount = 4000;
const int inProgressCount = 3000;
const int doneCount = 3000;

for (var i = 0; i < todoCount; i++)
{
    var task = new TaskItem
    {
        Title = $"Performance Test Task {i + 1}",
        AssignedUserId = random.Next(1, 5),
        Priority = (TaskPriority)random.Next(0, 3),
        DueDate = now.AddDays(random.Next(-20, 21)),
        Status = TaskStatus.ToDo,
        CreatedAt = now.AddDays(-random.Next(0, 60))
    };

    tasks.Add(task);
    historyDates[task] = (null, null);
}

for (var i = 0; i < inProgressCount; i++)
{
    var startedAt = now
        .AddDays(-random.Next(0, 30))
        .AddHours(-random.Next(0, 24));

    var createdAt = startedAt.AddHours(-random.Next(1, 73));

    var task = new TaskItem
    {
        Title = $"Performance Test Task {todoCount + i + 1}",
        AssignedUserId = random.Next(1, 5),
        Priority = (TaskPriority)random.Next(0, 3),
        DueDate = now.AddDays(random.Next(-20, 21)),
        Status = TaskStatus.InProgress,
        CreatedAt = createdAt
    };

    tasks.Add(task);
    historyDates[task] = (startedAt, null);
}

for (var i = 0; i < doneCount; i++)
{
    var completedAt = now
        .AddDays(-random.Next(0, 30))
        .AddHours(-random.Next(0, 24));

    var startedAt = completedAt
        .AddHours(-random.Next(1, 73));

    var createdAt = startedAt.AddHours(-random.Next(1, 73));

    var task = new TaskItem
    {
        Title = $"Performance Test Task {todoCount + inProgressCount + i + 1}",
        AssignedUserId = random.Next(1, 5),
        Priority = (TaskPriority)random.Next(0, 3),
        DueDate = now.AddDays(random.Next(-20, 21)),
        Status = TaskStatus.Done,
        CreatedAt = createdAt
    };

    tasks.Add(task);
    historyDates[task] = (startedAt, completedAt);
}

dbContext.Tasks.AddRange(tasks);
await dbContext.SaveChangesAsync();

var histories = new List<TaskStatusHistory>();

foreach (var task in tasks)
{
    var dates = historyDates[task];

    if (dates.StartedAt.HasValue)
    {
        histories.Add(new TaskStatusHistory
        {
            TaskItemId = task.Id,
            ChangedByUserId = task.AssignedUserId,
            FromStatus = TaskStatus.ToDo,
            ToStatus = TaskStatus.InProgress,
            ChangedAt = dates.StartedAt.Value
        });
    }

    if (dates.CompletedAt.HasValue)
    {
        histories.Add(new TaskStatusHistory
        {
            TaskItemId = task.Id,
            ChangedByUserId = task.AssignedUserId,
            FromStatus = TaskStatus.InProgress,
            ToStatus = TaskStatus.Done,
            ChangedAt = dates.CompletedAt.Value
        });
    }
}

dbContext.TaskStatusHistories.AddRange(histories);
await dbContext.SaveChangesAsync();

Console.WriteLine("Veri üretimi tamamlandı.");
Console.WriteLine($"Veritabanı: {databasePath}");
Console.WriteLine($"Kullanıcı sayısı: {await dbContext.Users.CountAsync()}");
Console.WriteLine($"Görev sayısı: {await dbContext.Tasks.CountAsync()}");
Console.WriteLine($"Durum geçmişi sayısı: {await dbContext.TaskStatusHistories.CountAsync()}");

var taskService = new TaskService(
    dbContext,
    new BenchmarkCurrentUserService());

// İlk sorgu ısınma içindir; ölçümlere dahil edilmez.
await taskService.GetWorkloadReportAsync();

const int measurementCount = 5;
var measurements = new List<double>();

Console.WriteLine();
Console.WriteLine("İş yükü raporu ölçümleri:");

for (var i = 0; i < measurementCount; i++)
{
    var stopwatch = Stopwatch.StartNew();

    var report = await taskService.GetWorkloadReportAsync();

    stopwatch.Stop();

    measurements.Add(stopwatch.Elapsed.TotalMilliseconds);

    Console.WriteLine(
        $"Ölçüm {i + 1}: {stopwatch.Elapsed.TotalMilliseconds:F2} ms");

    if (i == measurementCount - 1)
    {
        Console.WriteLine();
        Console.WriteLine("İş yükü raporu:");

        foreach (var user in report)
        {
            Console.WriteLine(
                $"{user.Username}: Açık={user.OpenTasks}, " +
                $"Gecikmiş={user.OverdueTasks}, " +
                $"Ortalama Tamamlanma={user.AverageCompletionTimeHours?.ToString("F2") ?? "Veri yok"} saat");
        }
    }
}

var average = measurements.Average();
var sortedMeasurements = measurements.OrderBy(x => x).ToList();
var median = sortedMeasurements[measurementCount / 2];

Console.WriteLine();
Console.WriteLine($"Ortalama sorgu süresi: {average:F2} ms");
Console.WriteLine($"Medyan sorgu süresi: {median:F2} ms");

public class BenchmarkCurrentUserService : ICurrentUserService
{
    public User User =>
        throw new NotSupportedException(
            "Workload report does not require a current user.");
}