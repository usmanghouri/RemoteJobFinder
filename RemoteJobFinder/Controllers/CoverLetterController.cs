using Microsoft.AspNetCore.Mvc;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

namespace RemoteJobFinder.Controllers;

[ApiController]
[Route("api/cover-letter")]
public class CoverLetterController : ControllerBase
{
    private readonly CoverLetterService _service;

    public CoverLetterController(CoverLetterService service) => _service = service;

    [HttpPost]
    public async Task<ActionResult<CoverLetterResponse>> Create(
        [FromBody] CoverLetterRequest request, CancellationToken ct)
    {
        try
        {
            var letter = await _service.GenerateAsync(request, ct);
            return Ok(new CoverLetterResponse { CoverLetter = letter });
        }
        catch (AiServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}