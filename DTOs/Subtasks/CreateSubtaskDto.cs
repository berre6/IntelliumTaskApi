using System.ComponentModel.DataAnnotations;

namespace IntelliumTaskApi.DTOs.Subtasks;

public class CreateSubtaskDto
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;
}