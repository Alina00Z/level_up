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
public class GroupStudentsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;

    public GroupStudentsController(AppDbContext context, AchievementService achievementService)
    {
        _context = context;
        _achievementService = achievementService;
    }

    private int GetCurrentTeacherId()
    {
        var teacherIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(teacherIdClaim, out var teacherId))
            throw new UnauthorizedAccessException();

        return teacherId;
    }

    private async Task<bool> CanCurrentTeacherManageGroupAsync(int groupId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.Groups
            .AnyAsync(group =>
                group.Id == groupId &&
                (group.TeacherId == teacherId ||
                 group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private async Task<bool> CanCurrentTeacherManageGroupStudentAsync(int groupStudentId)
    {
        var teacherId = GetCurrentTeacherId();

        return await _context.GroupStudents
            .AnyAsync(groupStudent =>
                groupStudent.Id == groupStudentId &&
                (groupStudent.Group!.TeacherId == teacherId ||
                 groupStudent.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));
    }

    private static bool IsGroupLocked(Group? group)
    {
        return group?.Status == GroupStatus.Completed ||
               group?.Status == GroupStatus.Archived;
    }

    private async Task<GroupStudent?> GetGroupStudentWithDetailsAsync(int id)
    {
        return await _context.GroupStudents
            .Include(gs => gs.Group)
            .Include(gs => gs.Student)
            .FirstOrDefaultAsync(gs => gs.Id == id);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetGroupStudents()
    {
        var groupStudents = await _context.GroupStudents
            .Include(gs => gs.Group)
            .Include(gs => gs.Student)
            .ToListAsync();

        return groupStudents.Select(ToGroupStudentResponse).ToList();
    }

    [HttpGet("group/{groupId}")]
    public async Task<ActionResult<IEnumerable<object>>> GetStudentsByGroup(int groupId)
    {
        var groupExists = await _context.Groups.AnyAsync(g => g.Id == groupId);

        if (!groupExists)
            return NotFound("Группа не найдена.");

        var groupStudents = await _context.GroupStudents
            .Include(gs => gs.Student)
            .Where(gs => gs.GroupId == groupId)
            .ToListAsync();

        return groupStudents.Select(ToGroupStudentResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> AddStudentToGroup(GroupStudent groupStudent)
    {
        var group = await _context.Groups
            .Include(g => g.GroupStudents)
            .FirstOrDefaultAsync(g => g.Id == groupStudent.GroupId);

        if (group == null)
            return BadRequest("Группа не найдена.");

        if (!await CanCurrentTeacherManageGroupAsync(group.Id))
            return Forbid();

        if (group.Status != GroupStatus.EnrollmentOpen)
            return BadRequest("Добавлять учеников можно только в группу с открытым набором.");

        var studentExists = await _context.Students
            .AnyAsync(s => s.Id == groupStudent.StudentId);

        if (!studentExists)
            return BadRequest("Ученик не найден.");

        var alreadyInGroup = await _context.GroupStudents
            .AnyAsync(gs =>
                gs.GroupId == groupStudent.GroupId &&
                gs.StudentId == groupStudent.StudentId);

        if (alreadyInGroup)
            return BadRequest("Ученик уже добавлен в эту группу.");

        var currentStudentsCount = await _context.GroupStudents
            .CountAsync(gs =>
                gs.GroupId == groupStudent.GroupId &&
                gs.Status == GroupStudentStatus.Active);

        if (currentStudentsCount >= group.MaxStudents)
            return BadRequest("В группе уже нет свободных мест.");

        groupStudent.Status = GroupStudentStatus.Active;
        groupStudent.JoinedAt = DateTime.UtcNow;

        _context.GroupStudents.Add(groupStudent);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetStudentsByGroup),
            new { groupId = groupStudent.GroupId },
            ToGroupStudentResponse(groupStudent)
        );
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/suspend")]
    public async Task<IActionResult> SuspendStudentInGroup(int id)
    {
        var groupStudent = await GetGroupStudentWithDetailsAsync(id);

        if (groupStudent == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupStudentAsync(id))
            return Forbid();

        if (IsGroupLocked(groupStudent.Group))
            return BadRequest("Нельзя менять статус ученика в завершённой или архивной группе.");

        if (groupStudent.Status != GroupStudentStatus.Active)
            return BadRequest("Приостановить можно только активного ученика.");

        groupStudent.Status = GroupStudentStatus.Suspended;

        await _context.SaveChangesAsync();
        await _achievementService.CheckCompletedGroupAchievementsAsync(groupStudent.StudentId);

        return Ok(ToGroupStudentResponse(groupStudent));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/activate")]
    public async Task<IActionResult> ActivateStudentInGroup(int id)
    {
        var groupStudent = await GetGroupStudentWithDetailsAsync(id);

        if (groupStudent == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupStudentAsync(id))
            return Forbid();

        if (IsGroupLocked(groupStudent.Group))
            return BadRequest("Нельзя менять статус ученика в завершённой или архивной группе.");

        if (groupStudent.Status != GroupStudentStatus.Suspended)
            return BadRequest("Активировать можно только приостановленного ученика.");

        var activeStudentsCount = await _context.GroupStudents
            .CountAsync(gs =>
                gs.GroupId == groupStudent.GroupId &&
                gs.Status == GroupStudentStatus.Active);

        var group = groupStudent.Group;

        if (group == null)
            return BadRequest("Группа не найдена.");

        if (activeStudentsCount >= group.MaxStudents)
            return BadRequest("В группе уже нет свободных мест.");

        groupStudent.Status = GroupStudentStatus.Active;

        await _context.SaveChangesAsync();

        return Ok(ToGroupStudentResponse(groupStudent));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/leave")]
    public async Task<IActionResult> MarkStudentAsLeft(int id)
    {
        var groupStudent = await GetGroupStudentWithDetailsAsync(id);

        if (groupStudent == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupStudentAsync(id))
            return Forbid();

        if (IsGroupLocked(groupStudent.Group))
            return BadRequest("Нельзя менять статус ученика в завершённой или архивной группе.");

        if (groupStudent.Status != GroupStudentStatus.Active &&
            groupStudent.Status != GroupStudentStatus.Suspended)
        {
            return BadRequest("Отметить выбывшим можно только активного или приостановленного ученика.");
        }

        groupStudent.Status = GroupStudentStatus.Left;

        await _context.SaveChangesAsync();

        return Ok(ToGroupStudentResponse(groupStudent));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> CompleteStudentInGroup(int id)
    {
        var groupStudent = await GetGroupStudentWithDetailsAsync(id);

        if (groupStudent == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupStudentAsync(id))
            return Forbid();

        if (IsGroupLocked(groupStudent.Group))
            return BadRequest("Нельзя менять статус ученика в завершённой или архивной группе.");

        if (groupStudent.Status != GroupStudentStatus.Active &&
            groupStudent.Status != GroupStudentStatus.Suspended)
        {
            return BadRequest("Завершить обучение можно только активному или приостановленному ученику.");
        }

        groupStudent.Status = GroupStudentStatus.Completed;

        await _context.SaveChangesAsync();
        await _achievementService.CheckCompletedCourseAchievementsAsync(groupStudent.StudentId);

        return Ok(ToGroupStudentResponse(groupStudent));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveStudentFromGroup(int id)
    {
        var groupStudent = await _context.GroupStudents
            .Include(gs => gs.Group)
            .FirstOrDefaultAsync(gs => gs.Id == id);

        if (groupStudent == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupStudentAsync(id))
            return Forbid();

        if (IsGroupLocked(groupStudent.Group))
            return BadRequest("Нельзя удалить ученика из завершённой или архивной группы.");

        if (groupStudent.Group != null &&
            groupStudent.Group.Status == GroupStatus.InProgress)
            return BadRequest("Нельзя удалить ученика из группы, где уже идет обучение. Используйте статус Left.");

        _context.GroupStudents.Remove(groupStudent);
        await _context.SaveChangesAsync();

        return NoContent();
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

    private static object ToGroupStudentResponse(GroupStudent groupStudent)
    {
        return new
        {
            groupStudent.Id,
            groupStudent.GroupId,
            groupStudent.StudentId,
            groupStudent.JoinedAt,
            groupStudent.Status,
            Student = groupStudent.Student == null ? null : ToStudentResponse(groupStudent.Student)
        };
    }
}
