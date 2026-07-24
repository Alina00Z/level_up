using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/gamification")]
[Authorize]
public class GamificationController : ControllerBase
{
    private readonly StudentGrowthService _studentGrowthService;

    public GamificationController(StudentGrowthService studentGrowthService)
    {
        _studentGrowthService = studentGrowthService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    [Authorize(Roles = "Student")]
    [HttpGet("student/dashboard")]
    public async Task<ActionResult<object>> GetStudentDashboard()
    {
        var studentId = GetCurrentUserId();
        return Ok(await _studentGrowthService.GetDashboardAsync(studentId));
    }
}
