using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Authorize]
public class RoadmapSectionsController : ControllerBase
{
    private readonly AppDbContext _context;

    public RoadmapSectionsController(AppDbContext context)
    {
        _context = context;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    private async Task<bool> CanViewCourseAsync(int courseId)
    {
        if (User.IsInRole("Teacher"))
            return await CanManageCourseAsync(courseId);

        if (User.IsInRole("Student"))
        {
            var studentId = GetCurrentUserId();
            return await _context.GroupStudents
                .AnyAsync(item => item.StudentId == studentId && item.Group!.CourseId == courseId);
        }

        return await _context.Courses.AnyAsync(item => item.Id == courseId && item.IsPublished);
    }

    private async Task<bool> CanManageCourseAsync(int courseId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();
        return await _context.CourseTeachers
            .AnyAsync(item => item.CourseId == courseId && item.TeacherId == teacherId);
    }

    [HttpGet("api/courses/{courseId}/roadmap-sections")]
    public async Task<ActionResult<IEnumerable<object>>> GetByCourse(int courseId)
    {
        var courseExists = await _context.Courses.AnyAsync(item => item.Id == courseId);
        if (!courseExists)
            return NotFound("Курс не найден.");

        if (!await CanViewCourseAsync(courseId))
            return Forbid();

        var sections = await _context.RoadmapSections
            .Where(item => item.CourseId == courseId)
            .OrderBy(item => item.OrderIndex)
            .ThenBy(item => item.Id)
            .ToListAsync();

        return sections.Select(ToSectionResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("api/courses/{courseId}/roadmap-sections")]
    public async Task<ActionResult<object>> Create(int courseId, RoadmapSectionRequest request)
    {
        if (!await CanManageCourseAsync(courseId))
            return Forbid();

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Название раздела обязательно.");

        var section = new RoadmapSection
        {
            CourseId = courseId,
            Title = request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim(),
            OrderIndex = request.OrderIndex,
            CreatedAt = DateTime.UtcNow
        };

        _context.RoadmapSections.Add(section);
        await _context.SaveChangesAsync();

        return Ok(ToSectionResponse(section));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("api/roadmap-sections/{id}")]
    public async Task<IActionResult> Update(int id, RoadmapSectionRequest request)
    {
        var section = await _context.RoadmapSections.FindAsync(id);
        if (section == null)
            return NotFound("Раздел не найден.");

        if (!await CanManageCourseAsync(section.CourseId))
            return Forbid();

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Название раздела обязательно.");

        section.Title = request.Title.Trim();
        section.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        section.Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim();
        section.OrderIndex = request.OrderIndex;
        section.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("api/roadmap-sections/{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var section = await _context.RoadmapSections.FindAsync(id);
        if (section == null)
            return NotFound("Раздел не найден.");

        if (!await CanManageCourseAsync(section.CourseId))
            return Forbid();

        var topics = await _context.CourseTopics
            .Where(item => item.RoadmapSectionId == id)
            .ToListAsync();
        foreach (var topic in topics)
        {
            topic.RoadmapSectionId = null;
        }

        _context.RoadmapSections.Remove(section);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static object ToSectionResponse(RoadmapSection section)
    {
        return new
        {
            section.Id,
            section.CourseId,
            section.Title,
            section.Description,
            section.Icon,
            section.OrderIndex,
            section.CreatedAt,
            section.UpdatedAt
        };
    }

    public class RoadmapSectionRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Icon { get; set; }
        public int OrderIndex { get; set; }
    }
}
