using backend.Data;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using backend.Enums;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CourseTopicsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StudentTopicProgressService _topicProgressService;
    private readonly AchievementService _achievementService;

    public CourseTopicsController(
        AppDbContext context,
        StudentTopicProgressService topicProgressService,
        AchievementService achievementService)
    {
        _context = context;
        _topicProgressService = topicProgressService;
        _achievementService = achievementService;
    }

    private int GetCurrentTeacherId()
    {
        var teacherIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(teacherIdClaim, out var teacherId))
            throw new UnauthorizedAccessException();

        return teacherId;
    }

    private async Task<bool> IsCourseTeacherAsync(int courseId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.CourseTeachers
            .AnyAsync(courseTeacher =>
                courseTeacher.CourseId == courseId &&
                courseTeacher.TeacherId == teacherId);
    }

    private bool IsTeacher() => User.IsInRole("Teacher");

    [HttpGet("course/{courseId}")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<object>>> GetTopicsByCourse(int courseId)
    {
        var courseExists = await _context.Courses.AnyAsync(c => c.Id == courseId);

        if (!courseExists)
            return NotFound("Курс не найден.");

        var topics = await _context.CourseTopics
            .Where(t => t.CourseId == courseId && t.ParentTopicId == null)
            .Include(t => t.Subtopics)
            .OrderBy(t => t.OrderIndex)
            .ToListAsync();

        var includeLessonTexts = User.IsInRole("Teacher") && await IsCourseTeacherAsync(courseId);
        return topics.Select(t => ToTopicResponse(t, includeLessonTexts)).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetTopic(int id)
    {
        var topic = await _context.CourseTopics
            .Include(t => t.Subtopics)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (topic == null)
            return NotFound();

        if (IsTeacher())
        {
            if (!await IsCourseTeacherAsync(topic.CourseId))
                return Forbid();
        }

        return ToTopicResponse(topic, includeLessonTexts: IsTeacher());
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<CourseTopic>> CreateTopic(CourseTopic topic)
    {
        var course = await _context.Courses.FindAsync(topic.CourseId);

        if (course == null)
            return BadRequest("Курс не найден.");

        if (!await IsCourseTeacherAsync(topic.CourseId))
            return Forbid();

        if (topic.ParentTopicId != null)
        {
            var parentTopic = await _context.CourseTopics.FindAsync(topic.ParentTopicId);

            if (parentTopic == null)
                return BadRequest("Родительская тема не найдена.");

            if (parentTopic.CourseId != topic.CourseId)
                return BadRequest("Родительская тема должна относиться к тому же курсу.");
        }

        if (topic.RoadmapSectionId.HasValue &&
            !await IsRoadmapSectionInCourseAsync(topic.RoadmapSectionId.Value, topic.CourseId))
        {
            return BadRequest("Раздел roadmap должен относиться к тому же курсу.");
        }

        _context.CourseTopics.Add(topic);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTopic), new { id = topic.Id }, ToTopicResponse(topic));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTopic(int id, CourseTopic updatedTopic)
    {
        var topic = await _context.CourseTopics.FindAsync(id);

        if (topic == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(topic.CourseId))
            return Forbid();

        topic.Title = updatedTopic.Title;
        topic.Description = updatedTopic.Description;
        topic.OrderIndex = updatedTopic.OrderIndex;
        topic.BasePoints = updatedTopic.BasePoints;
        topic.CompletionRule = updatedTopic.CompletionRule;

        if (updatedTopic.RoadmapSectionId.HasValue &&
            !await IsRoadmapSectionInCourseAsync(updatedTopic.RoadmapSectionId.Value, topic.CourseId))
        {
            return BadRequest("Раздел roadmap должен относиться к тому же курсу.");
        }

        topic.RoadmapSectionId = updatedTopic.RoadmapSectionId;

        await _context.SaveChangesAsync();
        await RecalculateTopicProgressForAllStudentsAsync(topic);

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}/lesson-texts")]
    public async Task<IActionResult> UpdateLessonTexts(int id, UpdateLessonTextsRequest request)
    {
        var topic = await _context.CourseTopics.FindAsync(id);

        if (topic == null)
            return NotFound("Тема не найдена.");

        if (!await IsCourseTeacherAsync(topic.CourseId))
            return Forbid();

        topic.LessonTeacherText = string.IsNullOrWhiteSpace(request.LessonTeacherText)
            ? null
            : request.LessonTeacherText;

        topic.LessonStudentText = string.IsNullOrWhiteSpace(request.LessonStudentText)
            ? null
            : request.LessonStudentText;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}/completion-rule")]
    public async Task<IActionResult> UpdateCompletionRule(int id, UpdateCompletionRuleRequest request)
    {
        var topic = await _context.CourseTopics.FindAsync(id);

        if (topic == null)
            return NotFound("Тема не найдена.");

        if (!await IsCourseTeacherAsync(topic.CourseId))
            return Forbid();

        topic.CompletionRule = request.CompletionRule;
        await _context.SaveChangesAsync();
        await RecalculateTopicProgressForAllStudentsAsync(topic);

        return NoContent();
    }

    private async Task RecalculateTopicProgressForAllStudentsAsync(CourseTopic topic)
    {
        var studentIds = await _context.GroupStudents
            .Where(item => item.Group!.CourseId == topic.CourseId)
            .Select(item => item.StudentId)
            .Distinct()
            .ToListAsync();

        foreach (var studentId in studentIds)
        {
            await _topicProgressService.RecalculateTopicProgressAsync(studentId, topic.Id);
            await _achievementService.CheckCompletedTopicsAchievementsAsync(studentId);
            await _achievementService.CheckCompletedCourseAchievementsAsync(studentId);
        }
    }

    private async Task<bool> IsRoadmapSectionInCourseAsync(int roadmapSectionId, int courseId)
    {
        return await _context.RoadmapSections
            .AnyAsync(item => item.Id == roadmapSectionId && item.CourseId == courseId);
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTopic(int id)
    {
        var topic = await _context.CourseTopics
            .Include(t => t.Subtopics)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (topic == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(topic.CourseId))
            return Forbid();

        if (topic.Subtopics.Any())
            return BadRequest("Нельзя удалить тему, у которой есть подтемы.");

        _context.CourseTopics.Remove(topic);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static object ToTopicResponse(CourseTopic topic, bool includeLessonTexts = false)
    {
        return new
        {
            topic.Id,
            topic.CourseId,
            topic.RoadmapSectionId,
            topic.ParentTopicId,
            topic.Title,
            topic.Description,
            topic.OrderIndex,
            topic.BasePoints,
            topic.CompletionRule,
            topic.LessonStudentText,
            LessonTeacherText = includeLessonTexts ? topic.LessonTeacherText : null,
            Subtopics = topic.Subtopics
                .OrderBy(subtopic => subtopic.OrderIndex)
                .Select(subtopic => new
                {
                    subtopic.Id,
                    subtopic.CourseId,
                    subtopic.RoadmapSectionId,
                    subtopic.ParentTopicId,
                    subtopic.Title,
                    subtopic.Description,
                    subtopic.OrderIndex,
                    subtopic.BasePoints,
                    subtopic.CompletionRule,
                    subtopic.LessonStudentText,
                    LessonTeacherText = includeLessonTexts ? subtopic.LessonTeacherText : null
                })
        };
    }

    public class UpdateLessonTextsRequest
    {
        public string? LessonTeacherText { get; set; }
        public string? LessonStudentText { get; set; }
    }

    public class UpdateCompletionRuleRequest
    {
        public TopicCompletionRule CompletionRule { get; set; }
    }
}
