
using IntelliumTaskApi.DTOs.Subtasks;
using IntelliumTaskApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace IntelliumTaskApi.Controllers;

[ApiController]
[Route("api/tasks/{taskId:int}/subtasks")]
public class SubtasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public SubtasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubtask(
        int taskId,
        [FromBody] CreateSubtaskDto dto)
    {
        var subtask = await _taskService.CreateSubtaskAsync(
            taskId,
            dto);

        if (subtask is null)
        {
            return NotFound(new
            {
                error = "Task not found."
            });
        }

        return Created(
            $"{Request.Path}/{subtask.Id}",
            subtask);
    }

    [HttpGet]
    public async Task<IActionResult> GetSubtasks(int taskId)
    {
        var subtasks = await _taskService.GetSubtasksAsync(taskId);

        if (subtasks is null)
        {
            return NotFound(new
            {
                error = "Task not found."
            });
        }

        return Ok(subtasks);
    }

    [HttpPatch("{subtaskId:int}/complete")]
    public async Task<IActionResult> CompleteSubtask(
        int taskId,
        int subtaskId)
    {
        var isCompleted = await _taskService.CompleteSubtaskAsync(
            taskId,
            subtaskId);

        if (!isCompleted)
        {
            return NotFound(new
            {
                error = "Subtask not found."
            });
        }

        return NoContent();
    }
}
