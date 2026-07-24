using backend.Data;
using backend.Enums;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GroupHomeworkAssignmentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public GroupHomeworkAssignmentsController(AppDbContext context)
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

    private async Task<bool> CanCurrentTeacherManageGroupAsync(int groupId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.Groups
            .AnyAsync(group =>
                group.Id == groupId &&
                (group.TeacherId == teacherId ||
                 group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private static DateTime? NormalizeNullableDate(DateTime? date)
    {
        if (!date.HasValue)
            return null;

        return DateTime.SpecifyKind(date.Value, DateTimeKind.Utc);
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> AssignHomeworkToGroup(AssignHomeworkToGroupRequest request)
    {
        if (!await CanCurrentTeacherManageGroupAsync(request.GroupId))
            return Forbid();

        var groupCourseId = await _context.Groups
            .Where(item => item.Id == request.GroupId)
            .Select(item => item.CourseId)
            .FirstOrDefaultAsync();

        var homeworkExists = await _context.HomeworkAssignments
            .AnyAsync(item =>
                item.Id == request.HomeworkAssignmentId &&
                item.CourseTopic!.CourseId == groupCourseId);

        if (!homeworkExists)
            return NotFound("Домашнее задание не найдено.");

        var exists = await _context.GroupHomeworkAssignments
            .AnyAsync(item =>
                item.GroupId == request.GroupId &&
                item.HomeworkAssignmentId == request.HomeworkAssignmentId);

        if (exists)
            return BadRequest("Это домашнее задание уже назначено группе.");

        var gha = new GroupHomeworkAssignment
        {
            GroupId = request.GroupId,
            HomeworkAssignmentId = request.HomeworkAssignmentId,
            DueDate = NormalizeNullableDate(request.DueDate),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.GroupHomeworkAssignments.Add(gha);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            gha.Id,
            gha.GroupId,
            gha.HomeworkAssignmentId,
            gha.DueDate,
            gha.CreatedAt,
            gha.UpdatedAt
        });
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}/due-date")]
    public async Task<IActionResult> UpdateDueDate(int id, UpdateDueDateRequest request)
    {
        var gha = await _context.GroupHomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == id);

        if (gha == null)
            return NotFound("Назначение домашнего задания не найдено.");

        if (!await CanCurrentTeacherManageGroupAsync(gha.GroupId))
            return Forbid();

        gha.DueDate = NormalizeNullableDate(request.DueDate);
        gha.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> UnassignHomeworkFromGroup(int id)
    {
        var gha = await _context.GroupHomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == id);

        if (gha == null)
            return NotFound("Назначение домашнего задания не найдено.");

        if (!await CanCurrentTeacherManageGroupAsync(gha.GroupId))
            return Forbid();

        _context.GroupHomeworkAssignments.Remove(gha);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("/api/group-homework-assignments/group/{groupId}/available")]
    [HttpGet("group/{groupId}/available")]
    public async Task<ActionResult<IEnumerable<object>>> GetAvailableHomeworkForGroup(int groupId)
    {
        if (!await CanCurrentTeacherManageGroupAsync(groupId))
            return Forbid();

        var group = await _context.Groups
            .FirstOrDefaultAsync(item => item.Id == groupId);

        if (group == null)
            return NotFound("Группа не найдена.");

        var assignments = await _context.HomeworkAssignments
            .Include(item => item.CourseTopic)
            .Where(item => item.CourseTopic != null && item.CourseTopic.CourseId == group.CourseId)
            .OrderBy(item => item.CourseTopic!.OrderIndex)
            .ThenBy(item => item.CreatedAt)
            .ToListAsync();

        var homeworkIds = assignments.Select(item => item.Id).ToList();
        var groupAssignments = await _context.GroupHomeworkAssignments
            .Where(item => item.GroupId == groupId && homeworkIds.Contains(item.HomeworkAssignmentId))
            .ToDictionaryAsync(item => item.HomeworkAssignmentId);

        return assignments.Select(assignment =>
        {
            groupAssignments.TryGetValue(assignment.Id, out var groupAssignment);

            return new
            {
                HomeworkAssignmentId = assignment.Id,
                CourseTopicId = assignment.CourseTopicId,
                TopicTitle = assignment.CourseTopic?.Title,
                HomeworkTitle = assignment.Title,
                assignment.MaxPoints,
                assignment.IsRequired,
                IsAssigned = groupAssignment != null,
                GroupHomeworkAssignmentId = groupAssignment?.Id,
                DueDate = groupAssignment?.DueDate
            };
        }).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("group/{groupId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetGroupDeadlines(int groupId)
    {
        if (!await CanCurrentTeacherManageGroupAsync(groupId))
            return Forbid();

        var items = await _context.GroupHomeworkAssignments
            .Include(item => item.HomeworkAssignment)
            .Where(item => item.GroupId == groupId)
            .OrderBy(item => item.DueDate)
            .ThenByDescending(item => item.CreatedAt)
            .ToListAsync();

        return items.Select(item => new
        {
            item.Id,
            item.GroupId,
            item.HomeworkAssignmentId,
            item.DueDate,
            item.CreatedAt,
            item.UpdatedAt,
            HomeworkAssignment = item.HomeworkAssignment == null ? null : new
            {
                item.HomeworkAssignment.Id,
                item.HomeworkAssignment.CourseTopicId,
                item.HomeworkAssignment.Title,
                item.HomeworkAssignment.MaxPoints,
                item.HomeworkAssignment.IsRequired,
                item.HomeworkAssignment.RequiresSubmission
            }
        }).ToList();
    }

    [Authorize(Roles = "Student")]
    [HttpGet("me/topic/{topicId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetMyTopicHomeworksWithDeadlines(int topicId)
    {
        var studentId = GetCurrentUserId();

        var groupIds = await _context.GroupStudents
            .Where(item =>
                item.StudentId == studentId &&
                item.Status == GroupStudentStatus.Active &&
                item.Group != null &&
                item.Group.Course != null &&
                item.Group.Course.Topics.Any(t => t.Id == topicId))
            .Select(item => item.GroupId)
            .ToListAsync();

        if (!groupIds.Any())
            return Forbid();

        var assignedHomeworks = await _context.GroupHomeworkAssignments
            .Include(item => item.HomeworkAssignment)
            .Where(item =>
                groupIds.Contains(item.GroupId) &&
                item.HomeworkAssignment != null &&
                item.HomeworkAssignment.CourseTopicId == topicId)
            .OrderBy(item => item.DueDate)
            .ToListAsync();

        return assignedHomeworks.Select(assignment => new
        {
            HomeworkAssignmentId = assignment.HomeworkAssignmentId,
            GroupHomeworkAssignmentId = assignment.Id,
            assignment.GroupId,
            assignment.HomeworkAssignment!.CourseTopicId,
            Title = assignment.HomeworkAssignment.Title,
            assignment.HomeworkAssignment.StudentText,
            assignment.HomeworkAssignment.MaxPoints,
            assignment.HomeworkAssignment.IsRequired,
            assignment.HomeworkAssignment.RequiresSubmission,
            assignment.HomeworkAssignment.CodeLanguage,
            assignment.HomeworkAssignment.StarterCode,
            DueDate = assignment.DueDate,
            DueDates = new[]
            {
                new
                {
                    assignment.GroupId,
                    GroupHomeworkAssignmentId = assignment.Id,
                    assignment.DueDate
                }
            }
        }).ToList<object>();
    }

    public class AssignHomeworkToGroupRequest
    {
        public int GroupId { get; set; }
        public int HomeworkAssignmentId { get; set; }
        public DateTime? DueDate { get; set; }
    }

    public class UpdateDueDateRequest
    {
        public DateTime? DueDate { get; set; }
    }
}
