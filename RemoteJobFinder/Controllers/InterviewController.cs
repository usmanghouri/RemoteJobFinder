using Microsoft.AspNetCore.Mvc;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

namespace RemoteJobFinder.Controllers;

[ApiController]
[Route("api/interview")]
public class InterviewController : ControllerBase
{
    private readonly InterviewService _service;

    public InterviewController(InterviewService service) => _service = service;

    [HttpPost("next")]
    public async Task<ActionResult<InterviewNextResponse>> Next(
        [FromBody] InterviewNextRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _service.NextAsync(request, ct));
        }
        catch (InterviewException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (AiServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [HttpPost("report")]
    public async Task<ActionResult<InterviewReport>> Report(
        [FromBody] InterviewReportRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _service.ReportAsync(request, ct));
        }
        catch (InterviewException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (AiServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }

    [HttpPost("report/pdf")]
    public IActionResult ReportPdf([FromBody] InterviewReport report)
    {
        if (report.Questions.Count is < 1 or > 10 || report.Strengths.Count > 10 || report.Improvements.Count > 10)
            return BadRequest(new { message = "Invalid report." });

        var bytes = InterviewPdf.Generate(report);
        return File(bytes, "application/pdf", "interview-report.pdf");
    }
}