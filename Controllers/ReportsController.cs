
using IntelliumTaskApi.DTOs.Reports;
using IntelliumTaskApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace IntelliumTaskApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly ITaskService _taskService;

    public ReportsController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    // Tüm kullanıcıların iş yükü raporunu döndürür.
    [HttpGet("workload")]
    [ProducesResponseType(typeof(List<WorkloadReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<WorkloadReportDto>>> GetWorkloadReport()
    {
        var report = await _taskService.GetWorkloadReportAsync();

        return Ok(report);
    }
}
