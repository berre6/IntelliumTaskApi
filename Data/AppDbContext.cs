
using IntelliumTaskApi.Models;
using Microsoft.EntityFrameworkCore;

namespace IntelliumTaskApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // Veritabanındaki tablolar.
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();
    public DbSet<TaskStatusHistory> TaskStatusHistories => Set<TaskStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Kullanıcı adı benzersiz olmalı.
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Username)
            .IsUnique();

        // Bir görevin atanmış bir kullanıcısı vardır.
        // Kullanıcı silinirse görevlerin silinmesini engeller.
        modelBuilder.Entity<TaskItem>()
            .HasOne(task => task.AssignedUser)
            .WithMany()
            .HasForeignKey(task => task.AssignedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bir görevin birden fazla alt görevi olabilir.
        modelBuilder.Entity<Subtask>()
            .HasOne(subtask => subtask.TaskItem)
            .WithMany(task => task.Subtasks)
            .HasForeignKey(subtask => subtask.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bir görevin birden fazla durum geçmişi kaydı olabilir.
        modelBuilder.Entity<TaskStatusHistory>()
            .HasOne(history => history.TaskItem)
            .WithMany(task => task.StatusHistories)
            .HasForeignKey(history => history.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // Durum değişikliğini yapan kullanıcıyı belirtir.
        modelBuilder.Entity<TaskStatusHistory>()
            .HasOne(history => history.ChangedByUser)
            .WithMany(user => user.StatusChanges)
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Görev filtreleri ve iş yükü raporu için indeksler.
        modelBuilder.Entity<TaskItem>()
            .HasIndex(task => new { task.AssignedUserId, task.Status });

        modelBuilder.Entity<TaskItem>()
            .HasIndex(task => new { task.Status, task.DueDate });

        modelBuilder.Entity<TaskStatusHistory>()
            .HasIndex(history => new
            {
                history.TaskItemId,
                history.ToStatus,
                history.ChangedAt
            });
    }
}
