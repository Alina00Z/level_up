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
public class AttendancesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;
    private readonly StudentTopicProgressService _topicProgressService;

    public AttendancesController(
        AppDbContext context,
        AchievementService achievementService,
        StudentTopicProgressService topicProgressService)
    {
        _context = context;
        _achievementService = achievementService;
        _topicProgressService = topicProgressService;
    }

    private int GetCurrentTeacherId()
    {
        var teacherIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(teacherIdClaim, out var teacherId))
            throw new UnauthorizedAccessException();

        return teacherId;
    }

    private bool IsCurrentUserStudent(int studentId)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return role == "Student" && int.TryParse(userId, out var currentStudentId) && currentStudentId == studentId;
    }

    private async Task<bool> CanCurrentTeacherManageAttendanceBySessionAsync(int sessionId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.Sessions
            .AnyAsync(session =>
                session.Id == sessionId &&
                (session.Group!.TeacherId == teacherId ||
                 session.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private async Task<bool> CanCurrentTeacherManageAttendanceAsync(int attendanceId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.Attendances
            .AnyAsync(attendance =>
                attendance.Id == attendanceId &&
                (attendance.Session!.Group!.TeacherId == teacherId ||
                 attendance.Session.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private static int GetAttendancePoints(AttendanceStatus status)
    {
        return status switch
        {
            AttendanceStatus.Present => 10,
            AttendanceStatus.Late => 5,
            AttendanceStatus.Excused => 2,
            AttendanceStatus.Absent => 0,
            _ => 0
        };
    }

    private static object ToStudentResponse(Student student)
    {
        var level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
        var requiredPointsForNextLevel = StudentLevelService.GetRequiredPointsForNextLevel(level);

        return new
        {
            student.Id,
            student.Name,
            student.Surname,
            student.Email,
            student.Phone,
            Points = student.TotalPoints,
            TotalPoints = student.TotalPoints,
            Level = level,
            ProgressToNextLevel = StudentLevelService.GetProgressToNextLevel(student.TotalPoints, level),
            RequiredPointsForNextLevel = requiredPointsForNextLevel,
            PointsToNextLevel = Math.Max(0, requiredPointsForNextLevel - student.TotalPoints)
        };
    }

    private static object ToAttendanceResponse(Attendance attendance)
    {
        return new
        {
            attendance.Id,
            attendance.SessionId,
            attendance.StudentId,
            attendance.Status,
            attendance.Comment,
            attendance.MarkedAt,
            PointsAwarded = GetAttendancePoints(attendance.Status),
            Student = attendance.Student == null ? null : ToStudentResponse(attendance.Student),
            Session = attendance.Session == null ? null : new
            {
                attendance.Session.Id,
                attendance.Session.GroupId,
                attendance.Session.CourseTopicId,
                attendance.Session.TeacherId,
                attendance.Session.StartTime,
                attendance.Session.EndTime,
                Status = GetActualSessionStatus(attendance.Session),
                CourseTopic = attendance.Session.CourseTopic == null ? null : new
                {
                    attendance.Session.CourseTopic.Id,
                    attendance.Session.CourseTopic.CourseId,
                    attendance.Session.CourseTopic.ParentTopicId,
                    attendance.Session.CourseTopic.Title,
                    attendance.Session.CourseTopic.Description,
                    attendance.Session.CourseTopic.OrderIndex,
                    attendance.Session.CourseTopic.BasePoints,
                    attendance.Session.CourseTopic.LessonStudentText
                }
            }
        };
    }

    private static SessionStatus GetActualSessionStatus(Session session)
    {
        if (session.Status == SessionStatus.Cancelled)
            return SessionStatus.Cancelled;

        var now = DateTime.UtcNow;

        if (now < session.StartTime)
            return SessionStatus.Planned;

        if (now <= session.EndTime)
            return SessionStatus.InProgress;

        return SessionStatus.Completed;
    }

    private async Task ApplyAttendancePointsAsync(Attendance attendance, int teacherId)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Id == attendance.StudentId);

        if (student == null)
            return;

        var points = GetAttendancePoints(attendance.Status);
        var transaction = await _context.StudentPointTransactions
            .FirstOrDefaultAsync(item =>
                item.StudentId == attendance.StudentId &&
                item.SessionId == attendance.SessionId &&
                item.Reason == StudentPointReason.Attendance);

        var previousAmount = transaction?.Amount ?? 0;

        if (transaction == null)
        {
            transaction = new StudentPointTransaction
            {
                StudentId = attendance.StudentId,
                SessionId = attendance.SessionId,
                Reason = StudentPointReason.Attendance,
                Amount = points,
                TeacherId = teacherId,
                CreatedAt = DateTime.UtcNow
            };

            _context.StudentPointTransactions.Add(transaction);
        }
        else
        {
            transaction.Amount = points;
            transaction.TeacherId = teacherId;
            transaction.CreatedAt = DateTime.UtcNow;
        }

        student.TotalPoints += points - previousAmount;
        student.TotalPoints = Math.Max(0, student.TotalPoints);
        student.Level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
    }

    private async Task RemoveAttendancePointsAsync(Attendance attendance)
    {
        var transaction = await _context.StudentPointTransactions
            .FirstOrDefaultAsync(item =>
                item.StudentId == attendance.StudentId &&
                item.SessionId == attendance.SessionId &&
                item.Reason == StudentPointReason.Attendance);

        if (transaction == null)
            return;

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Id == attendance.StudentId);

        if (student != null)
        {
            student.TotalPoints -= transaction.Amount;
            student.TotalPoints = Math.Max(0, student.TotalPoints);
            student.Level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
        }

        _context.StudentPointTransactions.Remove(transaction);
    }

    [HttpGet("session/{sessionId}")]
    [Authorize(Roles = "Teacher")]
    public async Task<ActionResult<IEnumerable<object>>> GetAttendancesBySession(int sessionId)
    {
        var sessionExists = await _context.Sessions.AnyAsync(s => s.Id == sessionId);

        if (!sessionExists)
            return NotFound("Занятие не найдено.");

        if (!await CanCurrentTeacherManageAttendanceBySessionAsync(sessionId))
            return Forbid();

        var attendances = await _context.Attendances
            .Include(a => a.Student)
            .Where(a => a.SessionId == sessionId)
            .OrderBy(a => a.Student!.Surname)
            .ThenBy(a => a.Student!.Name)
            .ToListAsync();

        return attendances.Select(ToAttendanceResponse).ToList();
    }

    [HttpGet("student/{studentId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetAttendancesByStudent(int studentId)
    {
        var studentExists = await _context.Students.AnyAsync(s => s.Id == studentId);

        if (!studentExists)
            return NotFound("Ученик не найден.");

        var query = _context.Attendances
            .Include(a => a.Session)
                .ThenInclude(s => s!.CourseTopic)
            .Where(a => a.StudentId == studentId)
            .AsQueryable();

        if (User.IsInRole("Student"))
        {
            if (!IsCurrentUserStudent(studentId))
                return Forbid();
        }
        else if (User.IsInRole("Teacher"))
        {
            var teacherId = GetCurrentTeacherId();

            query = query.Where(attendance =>
                attendance.Session!.Group!.TeacherId == teacherId ||
                attendance.Session.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId));
        }
        else
        {
            return Forbid();
        }

        var attendances = await query
            .OrderByDescending(a => a.MarkedAt)
            .ToListAsync();

        return attendances.Select(ToAttendanceResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> MarkAttendance(Attendance attendance)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
            .FirstOrDefaultAsync(s => s.Id == attendance.SessionId);

        if (session == null)
            return BadRequest("Занятие не найдено.");

        if (!await CanCurrentTeacherManageAttendanceBySessionAsync(session.Id))
            return Forbid();

        if (GetActualSessionStatus(session) != SessionStatus.InProgress)
            return BadRequest("Отмечать посещаемость можно только во время занятия.");

        var studentInGroup = await _context.GroupStudents
            .AnyAsync(gs =>
                gs.GroupId == session.GroupId &&
                gs.StudentId == attendance.StudentId &&
                gs.Status == GroupStudentStatus.Active);

        if (!studentInGroup)
            return BadRequest("Ученик не состоит в этой группе или не активен.");

        var alreadyMarked = await _context.Attendances
            .AnyAsync(a =>
                a.SessionId == attendance.SessionId &&
                a.StudentId == attendance.StudentId);

        if (alreadyMarked)
            return BadRequest("Посещаемость этого ученика уже отмечена.");

        attendance.MarkedAt = DateTime.UtcNow;

        _context.Attendances.Add(attendance);
        await ApplyAttendancePointsAsync(attendance, GetCurrentTeacherId());
        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateBySessionAsync(attendance.SessionId, attendance.StudentId);
        await _achievementService.CheckAttendanceAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckTotalPointsAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckCompletedTopicsAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckPerfectAttendanceAchievementsAsync(attendance.StudentId);

        await _context.Entry(attendance).Reference(a => a.Student).LoadAsync();

        return CreatedAtAction(
            nameof(GetAttendancesBySession),
            new { sessionId = attendance.SessionId },
            ToAttendanceResponse(attendance)
        );
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<ActionResult<object>> UpdateAttendance(int id, Attendance updatedAttendance)
    {
        var attendance = await _context.Attendances
            .Include(a => a.Session)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (attendance == null)
            return NotFound();

        if (!await CanCurrentTeacherManageAttendanceAsync(id))
            return Forbid();

        if (attendance.Session != null &&
            GetActualSessionStatus(attendance.Session) == SessionStatus.Completed)
        {
            return BadRequest("Нельзя изменять посещаемость завершённого занятия.");
        }

        attendance.Status = updatedAttendance.Status;
        attendance.Comment = updatedAttendance.Comment;
        attendance.MarkedAt = DateTime.UtcNow;

        await ApplyAttendancePointsAsync(attendance, GetCurrentTeacherId());
        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateBySessionAsync(attendance.SessionId, attendance.StudentId);
        await _achievementService.CheckAttendanceAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckTotalPointsAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckCompletedTopicsAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckCompletedCourseAchievementsAsync(attendance.StudentId);
        await _achievementService.CheckPerfectAttendanceAchievementsAsync(attendance.StudentId);
        await _context.Entry(attendance).Reference(a => a.Student).LoadAsync();

        return Ok(ToAttendanceResponse(attendance));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAttendance(int id)
    {
        var attendance = await _context.Attendances
            .Include(a => a.Session)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (attendance == null)
            return NotFound();

        if (!await CanCurrentTeacherManageAttendanceAsync(id))
            return Forbid();

        if (attendance.Session != null &&
            GetActualSessionStatus(attendance.Session) == SessionStatus.Completed)
        {
            return BadRequest("Нельзя удалить посещаемость завершённого занятия.");
        }

        await RemoveAttendancePointsAsync(attendance);
        var sessionId = attendance.SessionId;
        var studentId = attendance.StudentId;
        _context.Attendances.Remove(attendance);
        await _context.SaveChangesAsync();
        await _topicProgressService.RecalculateBySessionAsync(sessionId, studentId);

        return NoContent();
    }
}
