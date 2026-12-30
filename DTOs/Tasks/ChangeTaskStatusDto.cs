
using System.ComponentModel.DataAnnotations;
using IntelliumTaskApi.Models;
using TaskStatus = IntelliumTaskApi.Models.TaskStatus;

namespace IntelliumTaskApi.DTOs.Tasks;

public class ChangeTaskStatusDto
{
    [Required]
    [EnumDataType(typeof(TaskStatus))]
    public TaskStatus? NewStatus { get; set; }
}
