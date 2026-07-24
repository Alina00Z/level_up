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
public class SessionsController : ControllerBase
{
    private readonly AppDbContext _context;

    public SessionsController(AppDbContext context)
    {
        _context = context;
    }

    private int GetCurrentTeacherId()
    {
        var teacherIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(teacherIdClaim, out var teacherId))
            throw new UnauthorizedAccessException();

        return teacherId;
    }

    private async Task<bool> IsCourseTeacherAsync(int courseId, int teacherId)
    {
        return await _context.CourseTeachers
            .AnyAsync(courseTeacher =>
                courseTeacher.CourseId == courseId &&
                courseTeacher.TeacherId == teacherId);
    }

    private async Task<bool> CanCurrentTeacherManageSessionAsync(int sessionId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.Sessions
            .AnyAsync(session =>
                session.Id == sessionId &&
                (session.TeacherId == teacherId ||
                 session.Group!.TeacherId == teacherId ||
                 session.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private static SessionStatus GetActualStatus(Session session)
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

    private static void NormalizeSessionTimes(Session session)
    {
        session.StartTime = DateTime.SpecifyKind(session.StartTime, DateTimeKind.Utc);
        session.EndTime = DateTime.SpecifyKind(session.EndTime, DateTimeKind.Utc);
    }

    private static string? ValidateSessionTime(Session session)
    {
        if (session.StartTime == default)
            return "Укажите время начала занятия.";

        if (session.EndTime == default)
            return "Укажите время окончания занятия.";

        if (session.EndTime <= session.StartTime)
            return "Время окончания должно быть позже времени начала.";

        return null;
    }

    private static object ToSessionResponse(Session session)
    {
        var actualStatus = GetActualStatus(session);

        return new
        {
            session.Id,
            session.GroupId,
            session.CourseTopicId,
            session.TeacherId,
            session.StartTime,
            session.EndTime,
            Status = actualStatus,
            StoredStatus = session.Status,
            Group = session.Group == null ? null : new
            {
                session.Group.Id,
                session.Group.CourseId,
                session.Group.TeacherId,
                session.Group.Name,
                session.Group.StartDate,
                session.Group.EndDate,
                session.Group.Status,
                session.Group.MaxStudents
            },
            CourseTopic = session.CourseTopic == null ? null : new
            {
                session.CourseTopic.Id,
                session.CourseTopic.CourseId,
                session.CourseTopic.ParentTopicId,
                session.CourseTopic.Title,
                session.CourseTopic.Description,
                session.CourseTopic.OrderIndex,
                session.CourseTopic.BasePoints
            },
            Teacher = session.Teacher == null ? null : new
            {
                session.Teacher.Id,
                session.Teacher.Name,
                session.Teacher.Surname,
                session.Teacher.Email,
                session.Teacher.Phone
            }
        };
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetSessions()
    {
        var sessions = await _context.Sessions
            .Include(s => s.Group)
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        return sessions.Select(ToSessionResponse).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetSession(int id)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound();

        return ToSessionResponse(session);
    }

    [HttpGet("group/{groupId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetSessionsByGroup(int groupId)
    {
        var groupExists = await _context.Groups.AnyAsync(g => g.Id == groupId);

        if (!groupExists)
            return NotFound("Группа не найдена.");

        var sessions = await _context.Sessions
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .Where(s => s.GroupId == groupId)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        return sessions.Select(ToSessionResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> CreateSession(Session session)
    {
        var currentTeacherId = GetCurrentTeacherId();
        var group = await _context.Groups
            .Include(g => g.Course)
                .ThenInclude(c => c!.CourseTeachers)
            .FirstOrDefaultAsync(g => g.Id == session.GroupId);

        if (group == null)
            return BadRequest("Группа не найдена.");

        if (group.Course == null ||
            (group.TeacherId != currentTeacherId &&
             !group.Course.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == currentTeacherId)))
        {
            return Forbid();
        }

        if (group.Status == GroupStatus.Completed ||
            group.Status == GroupStatus.Archived)
        {
            return BadRequest("Нельзя создавать занятия для завершённой или архивной группы.");
        }

        NormalizeSessionTimes(session);

        var timeError = ValidateSessionTime(session);

        if (timeError != null)
            return BadRequest(timeError);

        var topic = await _context.CourseTopics
            .FirstOrDefaultAsync(t => t.Id == session.CourseTopicId);

        if (topic == null)
            return BadRequest("Тема курса не найдена.");

        if (topic.CourseId != group.CourseId)
            return BadRequest("Тема должна относиться к тому же курсу, что и группа.");

        if (session.TeacherId == 0)
            session.TeacherId = group.TeacherId;

        if (session.TeacherId != group.TeacherId &&
            !await IsCourseTeacherAsync(group.CourseId, session.TeacherId))
        {
            return BadRequest("Преподаватель занятия должен быть привязан к этому курсу.");
        }

        session.Status = SessionStatus.Planned;

        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetSession), new { id = session.Id }, ToSessionResponse(session));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSession(int id, Session updatedSession)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
                .ThenInclude(g => g!.Course)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound();

        if (!await CanCurrentTeacherManageSessionAsync(id))
            return Forbid();

        NormalizeSessionTimes(updatedSession);

        var timeError = ValidateSessionTime(updatedSession);

        if (timeError != null)
            return BadRequest(timeError);

        if (session.Group == null)
            return BadRequest("Группа не найдена.");

        var topic = await _context.CourseTopics
            .FirstOrDefaultAsync(t => t.Id == updatedSession.CourseTopicId);

        if (topic == null)
            return BadRequest("Тема курса не найдена.");

        if (topic.CourseId != session.Group.CourseId)
            return BadRequest("Тема должна относиться к тому же курсу, что и группа.");

        if (updatedSession.TeacherId == 0)
            updatedSession.TeacherId = session.Group.TeacherId;

        if (updatedSession.TeacherId != session.Group.TeacherId &&
            !await IsCourseTeacherAsync(session.Group.CourseId, updatedSession.TeacherId))
        {
            return BadRequest("Преподаватель занятия должен быть привязан к этому курсу.");
        }

        session.StartTime = updatedSession.StartTime;
        session.EndTime = updatedSession.EndTime;
        session.CourseTopicId = updatedSession.CourseTopicId;
        session.TeacherId = updatedSession.TeacherId;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/start")]
    public async Task<IActionResult> StartSession(int id)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound();

        if (!await CanCurrentTeacherManageSessionAsync(id))
            return Forbid();

        if (GetActualStatus(session) != SessionStatus.Planned)
            return BadRequest("Начать можно только запланированное занятие.");

        var now = DateTime.UtcNow;
        session.StartTime = now;

        if (session.EndTime <= now)
            session.EndTime = now.AddHours(1);

        session.Status = SessionStatus.Planned;

        await _context.SaveChangesAsync();

        return Ok(ToSessionResponse(session));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> CompleteSession(int id)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound();

        if (!await CanCurrentTeacherManageSessionAsync(id))
            return Forbid();

        if (GetActualStatus(session) != SessionStatus.InProgress)
            return BadRequest("Завершить можно только занятие, которое сейчас идет.");

        var now = DateTime.UtcNow;

        if (now <= session.StartTime)
            now = session.StartTime.AddMinutes(1);

        session.EndTime = now;
        session.Status = SessionStatus.Planned;

        await _context.SaveChangesAsync();

        return Ok(ToSessionResponse(session));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/cancel")]
    public async Task<IActionResult> CancelSession(int id)
    {
        var session = await _context.Sessions
            .Include(s => s.Group)
            .Include(s => s.CourseTopic)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (session == null)
            return NotFound();

        if (!await CanCurrentTeacherManageSessionAsync(id))
            return Forbid();

        if (session.Status == SessionStatus.Cancelled)
            return BadRequest("Занятие уже отменено.");

        session.Status = SessionStatus.Cancelled;

        await _context.SaveChangesAsync();

        return Ok(ToSessionResponse(session));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSession(int id)
    {
        var session = await _context.Sessions.FindAsync(id);

        if (session == null)
            return NotFound();

        if (!await CanCurrentTeacherManageSessionAsync(id))
            return Forbid();

        if (GetActualStatus(session) != SessionStatus.Planned)
            return BadRequest("Удалять можно только запланированное занятие.");

        _context.Sessions.Remove(session);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
