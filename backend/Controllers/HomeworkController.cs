using backend.Data;
using backend.Enums;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HomeworkController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;
    private readonly StudentTopicProgressService _topicProgressService;

    public HomeworkController(
        AppDbContext context,
        AchievementService achievementService,
        StudentTopicProgressService topicProgressService)
    {
        _context = context;
        _achievementService = achievementService;
        _topicProgressService = topicProgressService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    private async Task<bool> CanTeacherManageSessionAsync(int sessionId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.Sessions
            .AnyAsync(session =>
                session.Id == sessionId &&
                (session.TeacherId == teacherId ||
                 session.Group!.TeacherId == teacherId ||
                 session.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private async Task<bool> CanTeacherManageHomeworkAsync(int homeworkAssignmentId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.HomeworkAssignments
            .AnyAsync(assignment =>
                assignment.Id == homeworkAssignmentId &&
                (assignment.CourseTopic!.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId) ||
                 assignment.CourseTopic.Course.Groups.Any(group => group.TeacherId == teacherId)));
    }

    private async Task<bool> CanTeacherManageTopicAsync(int courseTopicId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        var courseId = await _context.CourseTopics
            .Where(item => item.Id == courseTopicId)
            .Select(item => item.CourseId)
            .FirstOrDefaultAsync();

        if (courseId <= 0)
            return false;

        return await _context.CourseTeachers
            .AnyAsync(item => item.CourseId == courseId && item.TeacherId == teacherId) ||
               await _context.Groups
                   .AnyAsync(item => item.CourseId == courseId && item.TeacherId == teacherId);
    }

    private async Task<bool> CanTeacherManageCourseAsync(int courseId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.CourseTeachers
            .AnyAsync(item => item.CourseId == courseId && item.TeacherId == teacherId) ||
               await _context.Groups
                   .AnyAsync(item => item.CourseId == courseId && item.TeacherId == teacherId);
    }

    private async Task<bool> IsStudentInSessionGroupAsync(int? sessionId, int studentId)
    {
        if (!sessionId.HasValue)
            return false;

        return await _context.Sessions
            .AnyAsync(session =>
                session.Id == sessionId.Value &&
                session.Group!.GroupStudents.Any(groupStudent =>
                    groupStudent.StudentId == studentId &&
                    groupStudent.Status != GroupStudentStatus.Left));
    }

    private async Task<bool> CanStudentViewHomeworkAsync(HomeworkAssignment assignment)
    {
        if (!User.IsInRole("Student"))
            return false;

        return await CanStudentViewTopicAsync(assignment.CourseTopicId, GetCurrentUserId());
    }

    private async Task<bool> CanStudentViewTopicAsync(int courseTopicId, int studentId)
    {
        var courseId = await _context.CourseTopics
            .Where(item => item.Id == courseTopicId)
            .Select(item => item.CourseId)
            .FirstOrDefaultAsync();

        if (courseId <= 0)
            return false;

        return await _context.GroupStudents
            .AnyAsync(item =>
                item.StudentId == studentId &&
                item.Status == GroupStudentStatus.Active &&
                item.Group!.CourseId == courseId);
    }

    private static object ToAssignmentResponse(HomeworkAssignment assignment, bool includeTeacherFields)
    {
        return new
        {
            assignment.Id,
            assignment.SessionId,
            assignment.CourseTopicId,
            assignment.Title,
            TeacherText = includeTeacherFields ? assignment.TeacherText : null,
            assignment.StudentText,
            assignment.MaxPoints,
            assignment.DueDate,
            assignment.IsRequired,
            assignment.RequiresSubmission,
            assignment.CodeLanguage,
            assignment.StarterCode,
            assignment.CreatedAt,
            assignment.UpdatedAt,
            CourseTopic = assignment.CourseTopic == null ? null : new
            {
                assignment.CourseTopic.Id,
                assignment.CourseTopic.CourseId,
                assignment.CourseTopic.ParentTopicId,
                assignment.CourseTopic.Title,
                assignment.CourseTopic.OrderIndex
            },
            Session = assignment.Session == null ? null : new
            {
                assignment.Session.Id,
                assignment.Session.GroupId,
                assignment.Session.CourseTopicId,
                assignment.Session.StartTime,
                assignment.Session.EndTime,
                CourseTopic = assignment.Session.CourseTopic == null ? null : new
                {
                    assignment.Session.CourseTopic.Id,
                    assignment.Session.CourseTopic.Title
                },
                Group = assignment.Session.Group == null ? null : new
                {
                    assignment.Session.Group.Id,
                    assignment.Session.Group.Name,
                    assignment.Session.Group.CourseId,
                    Course = assignment.Session.Group.Course == null ? null : new
                    {
                        assignment.Session.Group.Course.Id,
                        assignment.Session.Group.Course.Title
                    }
                }
            }
        };
    }

    private static object ToSubmissionResponse(HomeworkSubmission submission, bool includeAnswer)
    {
        return new
        {
            submission.Id,
            submission.HomeworkAssignmentId,
            submission.StudentId,
            AnswerText = includeAnswer ? submission.AnswerText : null,
            AnswerCode = includeAnswer ? submission.AnswerCode : null,
            submission.AttemptNumber,
            submission.Status,
            submission.PointsAwarded,
            submission.TeacherComment,
            submission.SubmittedAt,
            submission.CheckedAt,
            Versions = includeAnswer
                ? submission.Versions
                    .OrderBy(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.HomeworkSubmissionId,
                        version.VersionNumber,
                        version.AnswerText,
                        version.AnswerCode,
                        version.CreatedAt
                    })
                    .ToList()
                : [],
            Student = submission.Student == null ? null : new
            {
                submission.Student.Id,
                submission.Student.Name,
                submission.Student.Surname,
                submission.Student.Phone,
                submission.Student.Email,
                Points = submission.Student.TotalPoints,
                TotalPoints = submission.Student.TotalPoints,
                submission.Student.Level
            }
        };
    }

    private async Task ApplyHomeworkPointsAsync(HomeworkAssignment assignment, HomeworkSubmission submission)
    {
        var awarded = submission.PointsAwarded ?? 0;
        var transaction = await _context.StudentPointTransactions
            .FirstOrDefaultAsync(item =>
                item.StudentId == submission.StudentId &&
                item.HomeworkAssignmentId == assignment.Id &&
                item.Reason == StudentPointReason.Homework);

        var previousAmount = transaction?.Amount ?? 0;

        if (transaction == null)
        {
            transaction = new StudentPointTransaction
            {
                StudentId = submission.StudentId,
                SessionId = assignment.SessionId,
                HomeworkAssignmentId = assignment.Id,
                Reason = StudentPointReason.Homework,
                Amount = awarded,
                TeacherId = GetCurrentUserId(),
                CreatedAt = DateTime.UtcNow
            };

            _context.StudentPointTransactions.Add(transaction);
        }
        else
        {
            transaction.Amount = awarded;
            transaction.SessionId = assignment.SessionId;
            transaction.TeacherId = GetCurrentUserId();
            transaction.CreatedAt = DateTime.UtcNow;
        }

        var student = await _context.Students.FindAsync(submission.StudentId);

        if (student == null)
            return;

        student.TotalPoints += awarded - previousAmount;
        student.TotalPoints = Math.Max(0, student.TotalPoints);
        student.Level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
    }

    private async Task RemoveHomeworkPointsAsync(int homeworkAssignmentId)
    {
        var transactions = await _context.StudentPointTransactions
            .Where(item =>
                item.HomeworkAssignmentId == homeworkAssignmentId &&
                item.Reason == StudentPointReason.Homework)
            .ToListAsync();

        foreach (var transaction in transactions)
        {
            var student = await _context.Students.FindAsync(transaction.StudentId);

            if (student != null)
            {
                student.TotalPoints = Math.Max(0, student.TotalPoints - transaction.Amount);
                student.Level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
            }
        }

        _context.StudentPointTransactions.RemoveRange(transactions);
    }

    [HttpGet("session/{sessionId}")]
    public async Task<ActionResult<object?>> GetAssignmentBySession(int sessionId)
    {
        var assignment = await _context.HomeworkAssignments
            .Include(item => item.Session)
                .ThenInclude(session => session!.CourseTopic)
            .Include(item => item.Session)
                .ThenInclude(session => session!.Group)
                    .ThenInclude(group => group!.Course)
            .Include(item => item.CourseTopic)
            .FirstOrDefaultAsync(item => item.SessionId == sessionId);

        if (assignment == null)
            return Ok(null);

        if (User.IsInRole("Teacher"))
        {
            if (!await CanTeacherManageSessionAsync(sessionId))
                return Forbid();

            return Ok(ToAssignmentResponse(assignment, includeTeacherFields: true));
        }

        if (await CanStudentViewHomeworkAsync(assignment))
            return Ok(ToAssignmentResponse(assignment, includeTeacherFields: false));

        return Forbid();
    }

    [HttpGet("topic/{topicId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetAssignmentsByTopic(int topicId)
    {
        var topicExists = await _context.CourseTopics.AnyAsync(item => item.Id == topicId);

        if (!topicExists)
            return NotFound("Тема не найдена.");

        if (User.IsInRole("Teacher"))
        {
            if (!await CanTeacherManageTopicAsync(topicId))
                return Forbid();

            var teacherAssignments = await _context.HomeworkAssignments
                .Include(item => item.CourseTopic)
                .Where(item => item.CourseTopicId == topicId)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync();

            return teacherAssignments.Select(a => ToAssignmentResponse(a, includeTeacherFields: true)).ToList();
        }

        if (User.IsInRole("Student"))
        {
            var studentId = GetCurrentUserId();

            if (!await CanStudentViewTopicAsync(topicId, studentId))
                return Forbid();

            var groupIds = await _context.GroupStudents
                .Where(item =>
                    item.StudentId == studentId &&
                    item.Status == GroupStudentStatus.Active &&
                    item.Group!.Course!.Topics.Any(topic => topic.Id == topicId))
                .Select(item => item.GroupId)
                .ToListAsync();

            var studentAssignments = await _context.GroupHomeworkAssignments
                .Include(item => item.HomeworkAssignment)
                    .ThenInclude(item => item!.CourseTopic)
                .Where(item =>
                    groupIds.Contains(item.GroupId) &&
                    item.HomeworkAssignment != null &&
                    item.HomeworkAssignment.CourseTopicId == topicId)
                .OrderBy(item => item.DueDate)
                .ToListAsync();

            return studentAssignments.Select(item => new
            {
                Id = item.HomeworkAssignment!.Id,
                item.HomeworkAssignment.SessionId,
                item.HomeworkAssignment.CourseTopicId,
                item.HomeworkAssignment.Title,
                TeacherText = (string?)null,
                item.HomeworkAssignment.StudentText,
                item.HomeworkAssignment.MaxPoints,
                DueDate = item.DueDate,
                item.HomeworkAssignment.IsRequired,
                item.HomeworkAssignment.RequiresSubmission,
                item.HomeworkAssignment.CodeLanguage,
                item.HomeworkAssignment.StarterCode,
                item.HomeworkAssignment.CreatedAt,
                item.HomeworkAssignment.UpdatedAt,
                GroupHomeworkAssignmentId = item.Id,
                item.GroupId
            }).ToList<object>();
        }

        return Forbid();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("course/{courseId}/assignments")]
    public async Task<ActionResult<IEnumerable<object>>> GetAssignmentsByCourse(int courseId)
    {
        if (courseId <= 0)
            return BadRequest("Курс обязателен.");

        if (!await CanTeacherManageCourseAsync(courseId))
            return Forbid();

        var assignments = await _context.HomeworkAssignments
            .Include(item => item.CourseTopic)
            .Where(item => item.CourseTopic != null && item.CourseTopic.CourseId == courseId)
            .OrderBy(item => item.CourseTopic!.OrderIndex)
            .ThenBy(item => item.CreatedAt)
            .ToListAsync();

        var assignmentIds = assignments.Select(item => item.Id).ToList();
        var groupAssignments = await _context.GroupHomeworkAssignments
            .Include(item => item.Group)
            .Where(item => assignmentIds.Contains(item.HomeworkAssignmentId))
            .OrderBy(item => item.Group!.Name)
            .ToListAsync();

        var assignmentsByHomework = groupAssignments
            .GroupBy(item => item.HomeworkAssignmentId)
            .ToDictionary(group => group.Key, group => group.ToList());

        return assignments.Select(assignment =>
        {
            assignmentsByHomework.TryGetValue(assignment.Id, out var assignedGroups);
            assignedGroups ??= [];

            return new
            {
                assignment.Id,
                assignment.CourseTopicId,
                TopicTitle = assignment.CourseTopic?.Title,
                assignment.Title,
                assignment.TeacherText,
                assignment.StudentText,
                assignment.MaxPoints,
                assignment.IsRequired,
                assignment.RequiresSubmission,
                assignment.CodeLanguage,
                assignment.StarterCode,
                assignment.CreatedAt,
                assignment.UpdatedAt,
                AssignedGroupsCount = assignedGroups.Count,
                AssignedGroups = assignedGroups.Select(item => new
                {
                    GroupHomeworkAssignmentId = item.Id,
                    item.GroupId,
                    GroupName = item.Group?.Name,
                    item.DueDate
                }).ToList()
            };
        }).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("topic/{topicId}/assignments")]
    public async Task<ActionResult<object>> CreateTopicAssignment(int topicId, TopicHomeworkAssignmentRequest request)
    {
        if (topicId <= 0)
            return BadRequest("Тема обязательна.");

        if (request == null)
            return BadRequest("Некорректный запрос.");

        if (!await CanTeacherManageTopicAsync(topicId))
            return Forbid();

        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Название домашнего задания обязательно.");

        if (request.MaxPoints < 0)
            return BadRequest("Максимум баллов не может быть меньше нуля.");

        var assignment = new HomeworkAssignment
        {
            SessionId = null,
            CourseTopicId = topicId,
            Title = request.Title.Trim(),
            TeacherText = string.IsNullOrWhiteSpace(request.TeacherText) ? null : request.TeacherText.Trim(),
            StudentText = string.IsNullOrWhiteSpace(request.StudentText) ? null : request.StudentText.Trim(),
            MaxPoints = request.MaxPoints,
            DueDate = null,
            IsRequired = request.IsRequired,
            RequiresSubmission = request.RequiresSubmission,
            CodeLanguage = string.IsNullOrWhiteSpace(request.CodeLanguage) ? null : request.CodeLanguage.Trim(),
            StarterCode = string.IsNullOrWhiteSpace(request.StarterCode) ? null : request.StarterCode,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.HomeworkAssignments.Add(assignment);
        await _context.SaveChangesAsync();
        await RecalculateHomeworkTopicProgressAsync(assignment.Id);

        await _context.Entry(assignment).Reference(a => a.CourseTopic).LoadAsync();

        return Ok(ToAssignmentResponse(assignment, includeTeacherFields: true));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("assignments")]
    public async Task<ActionResult<object>> CreateAssignment(HomeworkAssignmentRequest request)
    {
        if (!request.SessionId.HasValue || request.SessionId <= 0)
            return BadRequest("Занятие обязательно.");

        if (!await CanTeacherManageSessionAsync(request.SessionId.Value))
            return Forbid();

        if (!await CanTeacherManageTopicAsync(request.CourseTopicId))
            return Forbid();

        if (await _context.HomeworkAssignments.AnyAsync(item => item.SessionId == request.SessionId.Value))
            return BadRequest("Для этого занятия уже создано домашнее задание.");

        var validationError = ValidateAssignmentRequest(request);

        if (validationError != null)
            return BadRequest(validationError);

        var assignment = new HomeworkAssignment
        {
            SessionId = request.SessionId.Value,
            CourseTopicId = request.CourseTopicId,
            Title = request.Title.Trim(),
            TeacherText = string.IsNullOrWhiteSpace(request.TeacherText) ? null : request.TeacherText.Trim(),
            StudentText = string.IsNullOrWhiteSpace(request.StudentText) ? null : request.StudentText.Trim(),
            MaxPoints = request.MaxPoints,
            DueDate = NormalizeNullableDate(request.DueDate),
            IsRequired = request.IsRequired,
            RequiresSubmission = request.RequiresSubmission,
            CodeLanguage = string.IsNullOrWhiteSpace(request.CodeLanguage) ? null : request.CodeLanguage.Trim(),
            StarterCode = string.IsNullOrWhiteSpace(request.StarterCode) ? null : request.StarterCode,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.HomeworkAssignments.Add(assignment);
        await _context.SaveChangesAsync();
        await RecalculateHomeworkTopicProgressAsync(assignment.Id);

        return CreatedAtAction(
            nameof(GetAssignmentBySession),
            new { sessionId = assignment.SessionId },
            ToAssignmentResponse(assignment, includeTeacherFields: true)
        );
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("assignments/{id}")]
    public async Task<IActionResult> UpdateAssignment(int id, HomeworkAssignmentRequest request)
    {
        var assignment = await _context.HomeworkAssignments
            .Include(item => item.Session)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (assignment == null)
            return NotFound("Домашнее задание не найдено.");

        if (!await CanTeacherManageHomeworkAsync(id))
            return Forbid();

        if (!await CanTeacherManageTopicAsync(request.CourseTopicId))
            return Forbid();

        var validationError = ValidateAssignmentRequest(request);

        if (validationError != null)
            return BadRequest(validationError);

        assignment.Title = request.Title.Trim();
        assignment.CourseTopicId = request.CourseTopicId;
        assignment.TeacherText = string.IsNullOrWhiteSpace(request.TeacherText) ? null : request.TeacherText.Trim();
        assignment.StudentText = string.IsNullOrWhiteSpace(request.StudentText) ? null : request.StudentText.Trim();
        assignment.MaxPoints = request.MaxPoints;
        assignment.DueDate = NormalizeNullableDate(request.DueDate);
        assignment.IsRequired = request.IsRequired;
        assignment.RequiresSubmission = request.RequiresSubmission;
        assignment.CodeLanguage = string.IsNullOrWhiteSpace(request.CodeLanguage) ? null : request.CodeLanguage.Trim();
        assignment.StarterCode = string.IsNullOrWhiteSpace(request.StarterCode) ? null : request.StarterCode;
        assignment.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await RecalculateHomeworkTopicProgressAsync(assignment.Id);

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("assignments/{id}")]
    public async Task<IActionResult> DeleteAssignment(int id)
    {
        var assignment = await _context.HomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == id);

        if (assignment == null)
            return NotFound("Домашнее задание не найдено.");

        if (!await CanTeacherManageHomeworkAsync(id))
            return Forbid();

        var topicId = assignment.CourseTopicId;
        var studentIds = await GetStudentIdsByTopicAsync(topicId);

        await RemoveHomeworkPointsAsync(id);
        _context.HomeworkAssignments.Remove(assignment);
        await _context.SaveChangesAsync();

        if (topicId > 0)
        {
            foreach (var studentId in studentIds)
            {
                await _topicProgressService.RecalculateTopicProgressAsync(studentId, topicId);
            }
        }

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("submissions/homework/{homeworkAssignmentId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetSubmissionsByHomework(int homeworkAssignmentId)
    {
        if (!await CanTeacherManageHomeworkAsync(homeworkAssignmentId))
            return Forbid();

        var submissions = await _context.HomeworkSubmissions
            .Include(item => item.Student)
            .Include(item => item.Versions)
            .Where(item => item.HomeworkAssignmentId == homeworkAssignmentId)
            .OrderBy(item => item.Student!.Surname)
            .ThenBy(item => item.Student!.Name)
            .ThenByDescending(item => item.AttemptNumber)
            .ToListAsync();

        return submissions.Select(item => ToSubmissionResponse(item, includeAnswer: true)).ToList();
    }

    [HttpGet("submissions/homework/{homeworkAssignmentId}/student/{studentId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetSubmissionsByStudent(
        int homeworkAssignmentId,
        int studentId)
    {
        var assignment = await _context.HomeworkAssignments.FindAsync(homeworkAssignmentId);

        if (assignment == null)
            return NotFound("Домашнее задание не найдено.");

        if (User.IsInRole("Student") && GetCurrentUserId() != studentId)
            return Forbid();

        if (User.IsInRole("Teacher"))
        {
            if (!await CanTeacherManageHomeworkAsync(homeworkAssignmentId))
                return Forbid();
        }
        else if (!await CanStudentViewTopicAsync(assignment.CourseTopicId, studentId))
        {
            return Forbid();
        }

        var submissions = await _context.HomeworkSubmissions
            .Include(item => item.Student)
            .Include(item => item.Versions)
            .Where(item =>
                item.HomeworkAssignmentId == homeworkAssignmentId &&
                item.StudentId == studentId)
            .OrderByDescending(item => item.AttemptNumber)
            .ToListAsync();

        return submissions.Select(item => ToSubmissionResponse(item, includeAnswer: true)).ToList();
    }

    [Authorize(Roles = "Student")]
    [HttpPost("submissions/submit")]
    public async Task<ActionResult<object>> SubmitHomework(HomeworkSubmitRequest request)
    {
        var studentId = GetCurrentUserId();
        var assignment = await _context.HomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == request.HomeworkAssignmentId);

        if (assignment == null)
            return NotFound("Домашнее задание не найдено.");

        if (!assignment.RequiresSubmission)
            return BadRequest("Это задание проверяется очно преподавателем.");

        if (!await CanStudentViewTopicAsync(assignment.CourseTopicId, studentId))
            return Forbid();

        if (string.IsNullOrWhiteSpace(request.AnswerText) &&
            string.IsNullOrWhiteSpace(request.AnswerCode))
        {
            return BadRequest("Ответ не может быть пустым.");
        }

        var latestSubmission = await _context.HomeworkSubmissions
            .Where(item =>
                item.HomeworkAssignmentId == assignment.Id &&
                item.StudentId == studentId)
            .OrderByDescending(item => item.AttemptNumber)
            .FirstOrDefaultAsync();

        if (latestSubmission?.Status == HomeworkSubmissionStatus.Submitted)
            return BadRequest("Работа уже отправлена и ожидает проверки.");

        if (latestSubmission?.Status == HomeworkSubmissionStatus.Checked &&
            latestSubmission.PointsAwarded >= assignment.MaxPoints)
        {
            return BadRequest("Работа уже проверена на максимальный балл.");
        }

        var submission = new HomeworkSubmission
        {
            HomeworkAssignmentId = assignment.Id,
            StudentId = studentId,
            AnswerText = string.IsNullOrWhiteSpace(request.AnswerText) ? null : request.AnswerText.Trim(),
            AnswerCode = string.IsNullOrWhiteSpace(request.AnswerCode) ? null : request.AnswerCode,
            AttemptNumber = (latestSubmission?.AttemptNumber ?? 0) + 1,
            Status = HomeworkSubmissionStatus.Submitted,
            SubmittedAt = DateTime.UtcNow
        };

        _context.HomeworkSubmissions.Add(submission);
        await _context.SaveChangesAsync();

        var version = new HomeworkSubmissionVersion
        {
            HomeworkSubmissionId = submission.Id,
            VersionNumber = submission.AttemptNumber,
            AnswerText = submission.AnswerText,
            AnswerCode = submission.AnswerCode,
            CreatedAt = submission.SubmittedAt ?? DateTime.UtcNow
        };

        _context.HomeworkSubmissionVersions.Add(version);
        await _context.SaveChangesAsync();
        submission.Versions.Add(version);
        await _topicProgressService.RecalculateByHomeworkAssignmentAsync(assignment.Id, studentId);

        return Ok(ToSubmissionResponse(submission, includeAnswer: true));
    }

    [HttpGet("submissions/{submissionId}/versions")]
    public async Task<ActionResult<IEnumerable<object>>> GetSubmissionVersions(int submissionId)
    {
        var submission = await _context.HomeworkSubmissions
            .Include(item => item.HomeworkAssignment)
            .FirstOrDefaultAsync(item => item.Id == submissionId);

        if (submission == null || submission.HomeworkAssignment == null)
            return NotFound("Сдача домашнего задания не найдена.");

        if (User.IsInRole("Student"))
        {
            if (GetCurrentUserId() != submission.StudentId)
                return Forbid();

            if (!await CanStudentViewTopicAsync(submission.HomeworkAssignment.CourseTopicId, submission.StudentId))
                return Forbid();
        }
        else if (User.IsInRole("Teacher"))
        {
            if (!await CanTeacherManageHomeworkAsync(submission.HomeworkAssignmentId))
                return Forbid();
        }
        else
        {
            return Forbid();
        }

        var versions = await _context.HomeworkSubmissionVersions
            .Where(item => item.HomeworkSubmissionId == submissionId)
            .OrderBy(item => item.VersionNumber)
            .ToListAsync();

        return versions.Select(version => new
        {
            version.Id,
            version.HomeworkSubmissionId,
            version.VersionNumber,
            version.AnswerText,
            version.AnswerCode,
            version.CreatedAt
        }).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("submissions/{submissionId}/review")]
    public async Task<ActionResult<object>> ReviewSubmission(int submissionId, HomeworkReviewRequest request)
    {
        var submission = await _context.HomeworkSubmissions
            .Include(item => item.HomeworkAssignment)
            .Include(item => item.Student)
            .FirstOrDefaultAsync(item => item.Id == submissionId);

        if (submission == null || submission.HomeworkAssignment == null)
            return NotFound("Сдача домашнего задания не найдена.");

        if (!await CanTeacherManageHomeworkAsync(submission.HomeworkAssignmentId))
            return Forbid();

        var validationError = ValidatePoints(request.PointsAwarded, submission.HomeworkAssignment.MaxPoints);

        if (validationError != null)
            return BadRequest(validationError);

        submission.PointsAwarded = request.PointsAwarded;
        submission.TeacherComment = string.IsNullOrWhiteSpace(request.TeacherComment) ? null : request.TeacherComment.Trim();
        submission.CheckedAt = DateTime.UtcNow;
        submission.Status = request.PointsAwarded >= submission.HomeworkAssignment.MaxPoints
            ? HomeworkSubmissionStatus.Checked
            : HomeworkSubmissionStatus.NeedsRevision;

        await ApplyHomeworkPointsAsync(submission.HomeworkAssignment, submission);
        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateByHomeworkAssignmentAsync(
            submission.HomeworkAssignmentId,
            submission.StudentId);
        await _achievementService.CheckTotalPointsAchievementsAsync(submission.StudentId);
        await _achievementService.CheckHomeworkAchievementsAsync(submission.StudentId);
        await _achievementService.CheckCompletedTopicsAchievementsAsync(submission.StudentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(submission.StudentId);

        return Ok(ToSubmissionResponse(submission, includeAnswer: true));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("submissions/offline-check")]
    public async Task<ActionResult<object>> OfflineCheck(HomeworkOfflineCheckRequest request)
    {
        var assignment = await _context.HomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == request.HomeworkAssignmentId);

        if (assignment == null)
            return NotFound("Домашнее задание не найдено.");

        if (!await CanTeacherManageHomeworkAsync(assignment.Id))
            return Forbid();

        if (assignment.RequiresSubmission)
            return BadRequest("Это задание требует отправки ответа учеником.");

        if (!await CanStudentViewTopicAsync(assignment.CourseTopicId, request.StudentId))
            return BadRequest("Ученик не относится к группе курса этого задания.");

        var validationError = ValidatePoints(request.PointsAwarded, assignment.MaxPoints);

        if (validationError != null)
            return BadRequest(validationError);

        var submission = await _context.HomeworkSubmissions
            .Include(item => item.Student)
            .Where(item =>
                item.HomeworkAssignmentId == assignment.Id &&
                item.StudentId == request.StudentId)
            .OrderByDescending(item => item.AttemptNumber)
            .FirstOrDefaultAsync();

        if (submission == null)
        {
            submission = new HomeworkSubmission
            {
                HomeworkAssignmentId = assignment.Id,
                StudentId = request.StudentId,
                AttemptNumber = 1
            };

            _context.HomeworkSubmissions.Add(submission);
        }

        submission.Status = HomeworkSubmissionStatus.Checked;
        submission.PointsAwarded = request.PointsAwarded;
        submission.TeacherComment = string.IsNullOrWhiteSpace(request.TeacherComment) ? null : request.TeacherComment.Trim();
        submission.CheckedAt = DateTime.UtcNow;

        await ApplyHomeworkPointsAsync(assignment, submission);
        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateByHomeworkAssignmentAsync(
            assignment.Id,
            request.StudentId);
        await _achievementService.CheckTotalPointsAchievementsAsync(request.StudentId);
        await _achievementService.CheckHomeworkAchievementsAsync(request.StudentId);
        await _achievementService.CheckCompletedTopicsAchievementsAsync(request.StudentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(request.StudentId);

        await _context.Entry(submission).Reference(item => item.Student).LoadAsync();

        return Ok(ToSubmissionResponse(submission, includeAnswer: true));
    }

    private static string? ValidateAssignmentRequest(HomeworkAssignmentRequest request)
    {
        if (request.CourseTopicId <= 0)
            return "Тема обязательна.";

        if (string.IsNullOrWhiteSpace(request.Title))
            return "Название домашнего задания обязательно.";

        if (request.MaxPoints < 0)
            return "Максимум баллов не может быть меньше нуля.";

        return null;
    }

    private static string? ValidatePoints(int points, int maxPoints)
    {
        if (points < 0)
            return "Баллы не могут быть меньше нуля.";

        if (points > maxPoints)
            return "Баллы не могут быть больше максимума за задание.";

        return null;
    }

    private static DateTime? NormalizeNullableDate(DateTime? date)
    {
        if (!date.HasValue)
            return null;

        return DateTime.SpecifyKind(date.Value, DateTimeKind.Utc);
    }

    private async Task RecalculateHomeworkTopicProgressAsync(int homeworkAssignmentId)
    {
        var assignment = await _context.HomeworkAssignments
            .FirstOrDefaultAsync(item => item.Id == homeworkAssignmentId);

        if (assignment == null)
            return;

        var studentIds = await GetStudentIdsByTopicAsync(assignment.CourseTopicId);

        foreach (var studentId in studentIds)
        {
            await _topicProgressService.RecalculateByHomeworkAssignmentAsync(assignment.Id, studentId);
        }
    }

    private async Task<List<int>> GetStudentIdsByTopicAsync(int topicId)
    {
        var courseId = await _context.CourseTopics
            .Where(item => item.Id == topicId)
            .Select(item => item.CourseId)
            .FirstOrDefaultAsync();

        if (courseId <= 0)
            return [];

        return await _context.GroupStudents
            .Where(item =>
                item.Group!.CourseId == courseId &&
                item.Status == GroupStudentStatus.Active)
            .Select(item => item.StudentId)
            .Distinct()
            .ToListAsync();
    }

    public class HomeworkAssignmentRequest
    {
        public int? SessionId { get; set; }
        public int CourseTopicId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? TeacherText { get; set; }
        public string? StudentText { get; set; }
        public int MaxPoints { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsRequired { get; set; } = true;
        public bool RequiresSubmission { get; set; }
        public string? CodeLanguage { get; set; }
        public string? StarterCode { get; set; }
    }

    public class TopicHomeworkAssignmentRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? TeacherText { get; set; }
        public string? StudentText { get; set; }
        public int MaxPoints { get; set; }
        public bool RequiresSubmission { get; set; }
        public string? CodeLanguage { get; set; }
        public string? StarterCode { get; set; }
        public bool IsRequired { get; set; } = true;
    }

    public class HomeworkSubmitRequest
    {
        public int HomeworkAssignmentId { get; set; }
        public string? AnswerText { get; set; }
        public string? AnswerCode { get; set; }
    }

    public class HomeworkReviewRequest
    {
        public int PointsAwarded { get; set; }
        public string? TeacherComment { get; set; }
    }

    public class HomeworkOfflineCheckRequest : HomeworkReviewRequest
    {
        public int HomeworkAssignmentId { get; set; }
        public int StudentId { get; set; }
    }

}
