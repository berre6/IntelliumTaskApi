using System.ComponentModel.DataAnnotations;
using IntelliumTaskApi.DTOs.Validation;
using IntelliumTaskApi.Models;

namespace IntelliumTaskApi.DTOs.Tasks;

public class UpdateTaskDto
{
    [Required]
    [NotWhitespace]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int AssignedUserId { get; set; }

    [EnumDataType(typeof(TaskPriority))]
    public TaskPriority Priority { get; set; }

    [Required]
    public DateTime? DueDate { get; set; }
}