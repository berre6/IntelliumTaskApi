using System.ComponentModel.DataAnnotations;
using IntelliumTaskApi.DTOs.Validation;

namespace IntelliumTaskApi.DTOs.Subtasks;

public class CreateSubtaskDto
{
    [Required]
    [NotWhitespace]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;
}