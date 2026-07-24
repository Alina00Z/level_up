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
public class StudentPointsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;

    public StudentPointsController(AppDbContext context, AchievementService achievementService)
    {
        _context = context;
        _achievementService = achievementService;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException();

        return userId;
    }

    private bool IsCurrentStudent(int studentId)
    {
        return User.IsInRole("Student") && GetCurrentUserId() == studentId;
    }

    private async Task<bool> CanCurrentTeacherManageStudentAsync(int studentId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.GroupStudents
            .AnyAsync(groupStudent =>
                groupStudent.StudentId == studentId &&
                (groupStudent.Group!.TeacherId == teacherId ||
                 groupStudent.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private async Task<bool> CanCurrentUserViewStudentAsync(int studentId)
    {
        return IsCurrentStudent(studentId) ||
               await CanCurrentTeacherManageStudentAsync(studentId);
    }

    private static object ToPointsSummary(Student student)
    {
        var level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
        var requiredPointsForNextLevel = StudentLevelService.GetRequiredPointsForNextLevel(level);

        return new
        {
            student.Id,
            Points = student.TotalPoints,
            TotalPoints = student.TotalPoints,
            Level = level,
            ProgressToNextLevel = StudentLevelService.GetProgressToNextLevel(student.TotalPoints, level),
            RequiredPointsForNextLevel = requiredPointsForNextLevel,
            PointsToNextLevel = Math.Max(0, requiredPointsForNextLevel - student.TotalPoints)
        };
    }

    private static object ToTransactionResponse(StudentPointTransaction transaction)
    {
        return new
        {
            transaction.Id,
            transaction.StudentId,
            transaction.Amount,
            transaction.Reason,
            transaction.CreatedAt,
            transaction.SessionId,
            transaction.TeacherId,
            Session = transaction.Session == null ? null : new
            {
                transaction.Session.Id,
                transaction.Session.GroupId,
                transaction.Session.CourseTopicId,
                transaction.Session.StartTime,
                transaction.Session.EndTime,
                CourseTopic = transaction.Session.CourseTopic == null ? null : new
                {
                    transaction.Session.CourseTopic.Id,
                    transaction.Session.CourseTopic.Title,
                    transaction.Session.CourseTopic.OrderIndex
                },
                Group = transaction.Session.Group == null ? null : new
                {
                    transaction.Session.Group.Id,
                    transaction.Session.Group.Name,
                    transaction.Session.Group.CourseId,
                    Course = transaction.Session.Group.Course == null ? null : new
                    {
                        transaction.Session.Group.Course.Id,
                        transaction.Session.Group.Course.Title
                    }
                }
            },
            Teacher = transaction.Teacher == null ? null : new
            {
                transaction.Teacher.Id,
                transaction.Teacher.Name,
                transaction.Teacher.Surname,
                transaction.Teacher.Email
            }
        };
    }

    private static void RecalculateStudentLevel(Student student)
    {
        student.TotalPoints = Math.Max(0, student.TotalPoints);
        student.Level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
    }

    [HttpGet("{studentId}")]
    public async Task<ActionResult<object>> GetStudentPoints(int studentId)
    {
        if (!await CanCurrentUserViewStudentAsync(studentId))
            return Forbid();

        var student = await _context.Students.FindAsync(studentId);

        if (student == null)
            return NotFound("Ученик не найден.");

        RecalculateStudentLevel(student);
        await _context.SaveChangesAsync();

        return ToPointsSummary(student);
    }

    [HttpGet("{studentId}/history")]
    public async Task<ActionResult<IEnumerable<object>>> GetStudentPointHistory(int studentId)
    {
        if (!await CanCurrentUserViewStudentAsync(studentId))
            return Forbid();

        var studentExists = await _context.Students.AnyAsync(student => student.Id == studentId);

        if (!studentExists)
            return NotFound("Ученик не найден.");

        var transactions = await _context.StudentPointTransactions
            .Include(transaction => transaction.Session)
                .ThenInclude(session => session!.CourseTopic)
            .Include(transaction => transaction.Session)
                .ThenInclude(session => session!.Group)
                    .ThenInclude(group => group!.Course)
            .Include(transaction => transaction.Teacher)
            .Where(transaction => transaction.StudentId == studentId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ToListAsync();

        return transactions.Select(ToTransactionResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("add")]
    public async Task<ActionResult<object>> AddStudentPoints(StudentPointRequest request)
    {
        if (request.Amount <= 0)
            return BadRequest("Количество баллов должно быть больше нуля.");

        return await AddManualTransactionAsync(request, Math.Abs(request.Amount), request.Reason ?? StudentPointReason.Manual);
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("remove")]
    public async Task<ActionResult<object>> RemoveStudentPoints(StudentPointRequest request)
    {
        if (request.Amount <= 0)
            return BadRequest("Количество баллов должно быть больше нуля.");

        return await AddManualTransactionAsync(request, -Math.Abs(request.Amount), request.Reason ?? StudentPointReason.Penalty);
    }

    private async Task<ActionResult<object>> AddManualTransactionAsync(
        StudentPointRequest request,
        int amount,
        StudentPointReason reason)
    {
        if (!await CanCurrentTeacherManageStudentAsync(request.StudentId))
            return Forbid();

        var student = await _context.Students.FindAsync(request.StudentId);

        if (student == null)
            return NotFound("Ученик не найден.");

        if (request.SessionId.HasValue)
        {
            var sessionMatchesStudent = await _context.GroupStudents
                .AnyAsync(groupStudent =>
                    groupStudent.StudentId == request.StudentId &&
                    groupStudent.Group!.Sessions.Any(session => session.Id == request.SessionId.Value));

            if (!sessionMatchesStudent)
                return BadRequest("Занятие не относится к группе этого ученика.");
        }

        var transaction = new StudentPointTransaction
        {
            StudentId = student.Id,
            Amount = amount,
            Reason = reason,
            SessionId = request.SessionId,
            TeacherId = GetCurrentUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _context.StudentPointTransactions.Add(transaction);

        student.TotalPoints += amount;
        RecalculateStudentLevel(student);

        await _context.SaveChangesAsync();
        await _achievementService.CheckTotalPointsAchievementsAsync(student.Id);

        return Ok(new
        {
            Transaction = ToTransactionResponse(transaction),
            Summary = ToPointsSummary(student)
        });
    }

    public class StudentPointRequest
    {
        public int StudentId { get; set; }
        public int Amount { get; set; }
        public StudentPointReason? Reason { get; set; }
        public int? SessionId { get; set; }
    }
}
