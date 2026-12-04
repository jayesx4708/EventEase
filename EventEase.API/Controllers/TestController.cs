using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventEase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    [HttpGet("authenticated")]
    [Authorize]
    public IActionResult Authenticated()
    {
        return Ok(new
        {
            message = "JWT authentication is working!",
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub"),
            name = User.Identity?.Name,
            isAuthenticated = User.Identity?.IsAuthenticated
        });
    }

    [HttpGet("participant")]
    [Authorize(Roles = "Participant")]
    public IActionResult ParticipantOnly()
    {
        return Ok(new
        {
            message = "Participant role authorization is working!"
        });
    }
}
