
using IntelliumTaskApi.DTOs.Tasks;
using IntelliumTaskApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace IntelliumTaskApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTasks(
        [FromQuery] TaskListQueryDto query)
    {
        try
        {
            var tasks = await _taskService.GetTasksAsync(query);
            return Ok(tasks);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpGet("{taskId:int}")]
    public async Task<IActionResult> GetTaskById(int taskId)
    {
        var task = await _taskService.GetTaskByIdAsync(taskId);

        if (task is null)
        {
            return NotFound(new { error = "Task not found." });
        }

        return Ok(task);
    }

    [HttpGet("{taskId:int}/history")]
    public async Task<IActionResult> GetTaskStatusHistory(int taskId)
    {
        var history = await _taskService.GetTaskStatusHistoryAsync(taskId);

        if (history is null)
        {
            return NotFound(new { error = "Task not found." });
        }

        return Ok(history);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask(
        [FromBody] CreateTaskDto dto)
    {
        try
        {
            var task = await _taskService.CreateTaskAsync(dto);

            return CreatedAtAction(
                nameof(GetTaskById),
                new { taskId = task.Id },
                task);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpPut("{taskId:int}")]
    public async Task<IActionResult> UpdateTask(
        int taskId,
        [FromBody] UpdateTaskDto dto)
    {
        try
        {
            var task = await _taskService.UpdateTaskAsync(taskId, dto);

            if (task is null)
            {
                return NotFound(new { error = "Task not found." });
            }

            return Ok(task);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }

    [HttpDelete("{taskId:int}")]
    public async Task<IActionResult> DeleteTask(int taskId)
    {
        var isDeleted = await _taskService.DeleteTaskAsync(taskId);

        if (!isDeleted)
        {
            return NotFound(new { error = "Task not found." });
        }

        return NoContent();
    }

    [HttpPatch("{taskId:int}/status")]
    public async Task<IActionResult> ChangeTaskStatus(
        int taskId,
        [FromBody] ChangeTaskStatusDto dto)
    {
        try
        {
            var isChanged = await _taskService.ChangeTaskStatusAsync(
                taskId,
                dto);

            if (!isChanged)
            {
                return NotFound(new { error = "Task not found." });
            }

            return NoContent();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { error = exception.Message });
        }
    }
}
