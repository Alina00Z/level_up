using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Models;
using backend.Data;
using backend.Services;
using backend.Enums;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StudentTopicProgressService _topicProgressService;

    public StudentsController(AppDbContext context, StudentTopicProgressService topicProgressService)
    {
        _context = context;
        _topicProgressService = topicProgressService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    private async Task<bool> IsCurrentStudentInCourseAsync(int courseId)
    {
        if (!User.IsInRole("Student"))
            return false;

        var studentId = GetCurrentUserId();

        return await _context.GroupStudents
            .AnyAsync(item =>
                item.StudentId == studentId &&
                item.Group!.CourseId == courseId);
    }

    private async Task<CourseTopic?> GetAccessibleTopicAsync(int topicId)
    {
        var topic = await _context.CourseTopics
            .FirstOrDefaultAsync(item => item.Id == topicId);

        if (topic == null)
            return null;

        return await IsCurrentStudentInCourseAsync(topic.CourseId) ? topic : null;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetStudents()
    {
        var students = await _context.Students.ToListAsync();
        return students.Select(ToStudentResponse).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetStudent(int id)
    {
        var student = await _context.Students.FindAsync(id);

        if (student == null)
            return NotFound();

        return ToStudentResponse(student);
    }

    [HttpPost]
    public async Task<ActionResult<Student>> CreateStudent(Student student)
    {
        _context.Students.Add(student);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetStudent), new { id = student.Id }, student);
    }

    [Authorize(Roles = "Student")]
    [HttpGet("me/courses/{courseId}/topic-progress")]
    public async Task<ActionResult<IEnumerable<object>>> GetMyTopicProgress(int courseId)
    {
        if (!await IsCurrentStudentInCourseAsync(courseId))
            return Forbid();

        var studentId = GetCurrentUserId();
        var topics = await _context.CourseTopics
            .Where(topic => topic.CourseId == courseId)
            .OrderBy(topic => topic.ParentTopicId)
            .ThenBy(topic => topic.OrderIndex)
            .ToListAsync();
        var progressByTopicId = await _context.StudentTopicProgresses
            .Where(progress =>
                progress.StudentId == studentId &&
                progress.CourseTopic!.CourseId == courseId)
            .ToDictionaryAsync(progress => progress.CourseTopicId);

        foreach (var topic in topics)
        {
            if (!progressByTopicId.ContainsKey(topic.Id))
                await _topicProgressService.RecalculateTopicProgressAsync(studentId, topic.Id);
        }

        progressByTopicId = await _context.StudentTopicProgresses
            .Where(progress =>
                progress.StudentId == studentId &&
                progress.CourseTopic!.CourseId == courseId)
            .ToDictionaryAsync(progress => progress.CourseTopicId);
        var topicIds = topics.Select(topic => topic.Id).ToList();
        var noteTopicIds = await _context.StudentTopicNotes
            .Where(note =>
                note.StudentId == studentId &&
                topicIds.Contains(note.CourseTopicId) &&
                (!string.IsNullOrWhiteSpace(note.Content) ||
                 !string.IsNullOrWhiteSpace(note.Notes) ||
                 !string.IsNullOrWhiteSpace(note.UnderstoodText) ||
                 !string.IsNullOrWhiteSpace(note.DifficultText)))
            .Select(note => note.CourseTopicId)
            .ToListAsync();
        var studentGroupIds = await _context.GroupStudents
            .Where(item =>
                item.StudentId == studentId &&
                item.Status == GroupStudentStatus.Active &&
                item.Group!.CourseId == courseId)
            .Select(item => item.GroupId)
            .ToListAsync();
        var homeworkTopicIds = await _context.GroupHomeworkAssignments
            .Where(item =>
                studentGroupIds.Contains(item.GroupId) &&
                item.HomeworkAssignment != null &&
                topicIds.Contains(item.HomeworkAssignment.CourseTopicId))
            .Select(item => item.HomeworkAssignment!.CourseTopicId)
            .Distinct()
            .ToListAsync();

        return topics.Select(topic =>
        {
            progressByTopicId.TryGetValue(topic.Id, out var progress);

            return (object)new
            {
                Id = progress?.Id,
                StudentId = studentId,
                CourseTopicId = topic.Id,
                AttendanceCompleted = progress?.AttendanceCompleted ?? false,
                HomeworkCompleted = progress?.HomeworkCompleted ?? false,
                IsCompleted = progress?.IsCompleted ?? false,
                IsManuallyCompleted = progress?.IsManuallyCompleted ?? false,
                MasteryLevel = progress?.MasteryLevel.ToString() ?? "NotStarted",
                HasNote = noteTopicIds.Contains(topic.Id),
                HasHomework = homeworkTopicIds.Contains(topic.Id),
                ManualComment = progress?.ManualComment,
                CompletedAt = progress?.CompletedAt,
                UpdatedAt = progress?.UpdatedAt
            };
        }).ToList();
    }

    [Authorize(Roles = "Student")]
    [HttpPatch("me/topics/{topicId}/progress")]
    public async Task<ActionResult<object>> UpdateMyTopicProgress(int topicId, StudentTopicProgressRequest request)
    {
        var topic = await GetAccessibleTopicAsync(topicId);

        if (topic == null)
            return NotFound("Тема не найдена или недоступна.");

        var studentId = GetCurrentUserId();
        var progress = await _topicProgressService.SetManualCompletionAsync(
            studentId,
            topicId,
            request.IsCompleted,
            null);

        if (progress == null)
            return NotFound("Прогресс не найден.");

        return Ok(new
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
            progress.UpdatedAt
        });
    }

    [Authorize(Roles = "Student")]
    [HttpGet("me/topics/{topicId}/note")]
    public async Task<ActionResult<object>> GetMyTopicNote(int topicId)
    {
        var topic = await GetAccessibleTopicAsync(topicId);

        if (topic == null)
            return NotFound("Тема не найдена или недоступна.");

        var studentId = GetCurrentUserId();
        var note = await _context.StudentTopicNotes
            .FirstOrDefaultAsync(item =>
                item.StudentId == studentId &&
                item.CourseTopicId == topicId);

        return Ok(new
        {
            Id = note?.Id,
            StudentId = studentId,
            CourseTopicId = topicId,
            Content = note?.Content ?? string.Empty,
            Notes = note?.Notes ?? note?.Content ?? string.Empty,
            UnderstoodText = note?.UnderstoodText ?? string.Empty,
            DifficultText = note?.DifficultText ?? string.Empty,
            UpdatedAt = note?.UpdatedAt
        });
    }

    [Authorize(Roles = "Student")]
    [HttpPut("me/topics/{topicId}/note")]
    public async Task<ActionResult<object>> SaveMyTopicNote(int topicId, StudentTopicNoteRequest request)
    {
        var topic = await GetAccessibleTopicAsync(topicId);

        if (topic == null)
            return NotFound("Тема не найдена или недоступна.");

        var studentId = GetCurrentUserId();
        var note = await _context.StudentTopicNotes
            .FirstOrDefaultAsync(item =>
                item.StudentId == studentId &&
                item.CourseTopicId == topicId);

        if (note == null)
        {
            note = new StudentTopicNote
            {
                StudentId = studentId,
                CourseTopicId = topicId
            };

            _context.StudentTopicNotes.Add(note);
        }

        note.Notes = request.Notes ?? request.Content ?? string.Empty;
        note.UnderstoodText = request.UnderstoodText ?? string.Empty;
        note.DifficultText = request.DifficultText ?? string.Empty;
        note.Content = request.Content ?? note.Notes;
        note.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateTopicProgressAsync(studentId, topicId);

        return Ok(new
        {
            note.Id,
            note.StudentId,
            note.CourseTopicId,
            note.Content,
            note.Notes,
            note.UnderstoodText,
            note.DifficultText,
            note.UpdatedAt
        });
    }

    private static object ToStudentResponse(Student student)
    {
        var level = StudentLevelService.GetLevelByPoints(student.TotalPoints);

        return new
        {
            student.Id,
            student.Name,
            student.Surname,
            student.BirthDate,
            student.Email,
            student.Phone,
            Points = student.TotalPoints,
            TotalPoints = student.TotalPoints,
            Level = level,
            ProgressToNextLevel = StudentLevelService.GetProgressToNextLevel(student.TotalPoints, level),
            RequiredPointsForNextLevel = StudentLevelService.GetRequiredPointsForNextLevel(level),
            student.CreatedAt,
            student.IsActive
        };
    }

    public class StudentTopicProgressRequest
    {
        public bool IsCompleted { get; set; }
    }

    public class StudentTopicNoteRequest
    {
        public string? Content { get; set; }
        public string? Notes { get; set; }
        public string? UnderstoodText { get; set; }
        public string? DifficultText { get; set; }
    }
}
