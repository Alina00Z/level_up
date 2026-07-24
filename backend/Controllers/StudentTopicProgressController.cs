using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/student-topic-progress")]
[Authorize]
public class StudentTopicProgressController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StudentTopicProgressService _topicProgressService;
    private readonly AchievementService _achievementService;

    public StudentTopicProgressController(
        AppDbContext context,
        StudentTopicProgressService topicProgressService,
        AchievementService achievementService)
    {
        _context = context;
        _topicProgressService = topicProgressService;
        _achievementService = achievementService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    private async Task<bool> IsStudentInCourseAsync(int studentId, int courseId)
    {
        return await _context.GroupStudents
            .AnyAsync(item =>
                item.StudentId == studentId &&
                item.Group!.CourseId == courseId);
    }

    private async Task<bool> CanCurrentTeacherManageCourseAsync(int courseId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.CourseTeachers
            .AnyAsync(item =>
                item.CourseId == courseId &&
                item.TeacherId == teacherId) ||
            await _context.Groups
                .AnyAsync(item =>
                    item.CourseId == courseId &&
                    item.TeacherId == teacherId);
    }

    private async Task<bool> CanCurrentUserReadStudentCourseAsync(int studentId, int courseId)
    {
        if (User.IsInRole("Student"))
            return GetCurrentUserId() == studentId && await IsStudentInCourseAsync(studentId, courseId);

        return await CanCurrentTeacherManageCourseAsync(courseId);
    }

    [HttpGet("student/{studentId}/course/{courseId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetStudentCourseProgress(int studentId, int courseId)
    {
        if (!await CanCurrentUserReadStudentCourseAsync(studentId, courseId))
            return Forbid();

        await _topicProgressService.RecalculateCourseProgressAsync(studentId, courseId);

        var progressItems = await _context.StudentTopicProgresses
            .Include(item => item.CourseTopic)
            .Where(item =>
                item.StudentId == studentId &&
                item.CourseTopic!.CourseId == courseId)
            .OrderBy(item => item.CourseTopic!.ParentTopicId)
            .ThenBy(item => item.CourseTopic!.OrderIndex)
            .ToListAsync();

        return progressItems.Select(ToProgressResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("group/{groupId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetGroupProgress(int groupId)
    {
        var group = await _context.Groups
            .Include(item => item.GroupStudents)
                .ThenInclude(item => item.Student)
            .FirstOrDefaultAsync(item => item.Id == groupId);

        if (group == null)
            return NotFound("Группа не найдена.");

        if (!await CanCurrentTeacherManageCourseAsync(group.CourseId))
            return Forbid();

        foreach (var groupStudent in group.GroupStudents)
        {
            await _topicProgressService.RecalculateCourseProgressAsync(groupStudent.StudentId, group.CourseId);
        }

        var studentIds = group.GroupStudents
            .Select(groupStudent => groupStudent.StudentId)
            .ToList();

        var progressItems = await _context.StudentTopicProgresses
            .Include(item => item.CourseTopic)
            .Where(item =>
                item.CourseTopic!.CourseId == group.CourseId &&
                studentIds.Contains(item.StudentId))
            .ToListAsync();

        return group.GroupStudents
            .OrderBy(item => item.Student!.Surname)
            .ThenBy(item => item.Student!.Name)
            .Select(groupStudent => new
            {
                groupStudent.StudentId,
                Student = groupStudent.Student == null ? null : new
                {
                    groupStudent.Student.Id,
                    groupStudent.Student.Name,
                    groupStudent.Student.Surname,
                    groupStudent.Student.Phone,
                    groupStudent.Student.Email
                },
                Progress = progressItems
                    .Where(progress => progress.StudentId == groupStudent.StudentId)
                    .Select(ToProgressResponse)
            })
            .ToList<object>();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("student/{studentId}/topics/{topicId}/manual")]
    public async Task<ActionResult<object>> SetManualCompletion(
        int studentId,
        int topicId,
        ManualTopicProgressRequest request)
    {
        var topic = await _context.CourseTopics.FindAsync(topicId);

        if (topic == null)
            return NotFound("Тема не найдена.");

        if (!await IsStudentInCourseAsync(studentId, topic.CourseId))
            return BadRequest("Ученик не относится к этому курсу.");

        if (!await CanCurrentTeacherManageCourseAsync(topic.CourseId))
            return Forbid();

        var progress = await _topicProgressService.SetManualCompletionAsync(
            studentId,
            topicId,
            request.IsCompleted,
            request.Comment);

        if (progress == null)
            return NotFound("Прогресс не найден.");

        await _context.Entry(progress).Reference(item => item.CourseTopic).LoadAsync();
        await _achievementService.CheckCompletedTopicsAchievementsAsync(studentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(studentId);

        return Ok(ToProgressResponse(progress));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("student/{studentId}/course/{courseId}/recalculate")]
    public async Task<IActionResult> RecalculateStudentCourseProgress(int studentId, int courseId)
    {
        if (!await IsStudentInCourseAsync(studentId, courseId))
            return BadRequest("Ученик не относится к этому курсу.");

        if (!await CanCurrentTeacherManageCourseAsync(courseId))
            return Forbid();

        await _topicProgressService.RecalculateCourseProgressAsync(studentId, courseId);
        await _achievementService.CheckCompletedTopicsAchievementsAsync(studentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(studentId);

        return NoContent();
    }

    private static object ToProgressResponse(StudentTopicProgress progress)
    {
        return new
        {
            progress.Id,
            progress.StudentId,
            progress.CourseTopicId,
            progress.AttendanceCompleted,
            progress.HomeworkCompleted,
            progress.IsCompleted,
            progress.IsManuallyCompleted,
            MasteryLevel = progress.MasteryLevel.ToString(),
            progress.ManualComment,
            progress.CompletedAt,
            progress.UpdatedAt,
            CourseTopic = progress.CourseTopic == null ? null : new
            {
                progress.CourseTopic.Id,
                progress.CourseTopic.CourseId,
                progress.CourseTopic.ParentTopicId,
                progress.CourseTopic.Title,
                progress.CourseTopic.OrderIndex,
                progress.CourseTopic.CompletionRule
            }
        };
    }

    public class ManualTopicProgressRequest
    {
        public bool IsCompleted { get; set; }
        public string? Comment { get; set; }
    }
}
