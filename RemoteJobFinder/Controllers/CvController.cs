using Microsoft.AspNetCore.Mvc;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

namespace RemoteJobFinder.Controllers;

[ApiController]
[Route("api/cv")]
public class CvController : ControllerBase
{
    private readonly CvTextExtractor _extractor;
    private readonly CvReviewService _review;

    public CvController(CvTextExtractor extractor, CvReviewService review)
    {
        _extractor = extractor;
        _review = review;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<CvUploadResponse>> Upload(IFormFile file, CancellationToken ct)
    {
        try
        {
            var (text, truncated) = await _extractor.ExtractAsync(file, ct);
            return Ok(new CvUploadResponse
            {
                FileName = Path.GetFileName(file.FileName),
                Text = text,
                Characters = text.Length,
                Truncated = truncated
            });
        }
        catch (CvParseException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("review")]
    public async Task<ActionResult<CvReviewResult>> Review([FromBody] CvReviewRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _review.ReviewAsync(request, ct));
        }
        catch (AiServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}