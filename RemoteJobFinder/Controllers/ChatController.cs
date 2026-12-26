using Microsoft.AspNetCore.Mvc;
using RemoteJobFinder.Models;
using RemoteJobFinder.Services;

namespace RemoteJobFinder.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly JobChatService _service;

    public ChatController(JobChatService service) => _service = service;

    [HttpPost("message")]
    public async Task<ActionResult<ChatResponse>> Message([FromBody] ChatRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _service.HandleAsync(request, ct));
        }
        catch (AiServiceException ex)
        {
            return StatusCode(ex.StatusCode, new { message = ex.Message });
        }
    }
}