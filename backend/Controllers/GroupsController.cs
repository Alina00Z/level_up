using backend.Data;
using backend.Enums;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using backend.DTOs.Groups;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;

    public GroupsController(AppDbContext context, AchievementService achievementService)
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

    private async Task<bool> IsCourseTeacherAsync(int courseId, int teacherId)
    {
        return await _context.CourseTeachers
            .AnyAsync(courseTeacher =>
                courseTeacher.CourseId == courseId &&
                courseTeacher.TeacherId == teacherId);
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

    private static string GetTeacherHomeworkStatus(
        bool requiresSubmission,
        DateTime? dueDate,
        HomeworkSubmission? latestSubmission)
    {
        if (!requiresSubmission)
            return latestSubmission == null ? "OfflineCheckRequired" : "OfflineChecked";

        if (latestSubmission == null)
        {
            return dueDate.HasValue && dueDate.Value < DateTime.UtcNow
                ? "Overdue"
                : "NotSubmitted";
        }

        return latestSubmission.Status switch
        {
            HomeworkSubmissionStatus.Submitted => "Submitted",
            HomeworkSubmissionStatus.NeedsRevision => "NeedsRevision",
            HomeworkSubmissionStatus.Checked => "Checked",
            _ => "NotSubmitted"
        };
    }

    // -------------- PUBLIC -------------------
    [HttpGet("public/course/{courseId}")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<object>>> GetPublicGroupsByCourse(int courseId)
    {
        var courseExists = await _context.Courses
            .AnyAsync(c => c.Id == courseId && c.IsPublished);

        if (!courseExists)
            return NotFound("Опубликованный курс не найден.");

        var groups = await _context.Groups
            .Where(g =>
                g.CourseId == courseId &&
                g.Status != GroupStatus.Archived)
            .Include(g => g.Course)
            .Include(g => g.Teacher)
            .OrderBy(g => g.StartDate)
            .ToListAsync();

        return groups.Select(group => ToGroupResponse(group)).ToList();
    }

    // --------------------- [END PUBLIC] ---------------------

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetGroups()
    {
        var groups = await _context.Groups
            .Include(g => g.Course)
            .Include(g => g.Teacher)
            .Include(g => g.GroupStudents)
                .ThenInclude(gs => gs.Student)
            .ToListAsync();

        return groups.Select(group => ToGroupResponse(group)).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetGroup(int id)
    {
        var group = await _context.Groups
            .Include(g => g.Course)
            .Include(g => g.Teacher)
            .Include(g => g.GroupStudents)
                .ThenInclude(gs => gs.Student)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
            return NotFound();

        return ToGroupResponse(group, includeStudents: true);
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("{groupId}/students/{studentId}/homework")]
    public async Task<ActionResult<IEnumerable<object>>> GetStudentHomeworkInGroup(int groupId, int studentId)
    {
        var group = await _context.Groups
            .FirstOrDefaultAsync(item => item.Id == groupId);

        if (group == null)
            return NotFound("Группа не найдена.");

        var studentInGroup = await _context.GroupStudents
            .AnyAsync(item =>
                item.GroupId == groupId &&
                item.StudentId == studentId);

        if (!studentInGroup)
            return BadRequest("Ученик не состоит в этой группе.");

        if (!await CanCurrentTeacherManageGroupAsync(groupId))
            return StatusCode(StatusCodes.Status403Forbidden, "Нет прав на просмотр домашних заданий этой группы.");

        var groupAssignments = await _context.GroupHomeworkAssignments
            .Include(item => item.HomeworkAssignment)
                .ThenInclude(item => item!.CourseTopic)
            .Where(item =>
                item.GroupId == groupId &&
                item.HomeworkAssignment != null)
            .OrderBy(item => item.DueDate)
            .ThenBy(item => item.HomeworkAssignment!.Title)
            .ToListAsync();

        var homeworkAssignmentIds = groupAssignments
            .Select(item => item.HomeworkAssignmentId)
            .Distinct()
            .ToList();

        var latestSubmissions = await _context.HomeworkSubmissions
            .Where(item =>
                item.StudentId == studentId &&
                homeworkAssignmentIds.Contains(item.HomeworkAssignmentId))
            .OrderByDescending(item => item.AttemptNumber)
            .ThenByDescending(item => item.SubmittedAt)
            .ThenByDescending(item => item.CheckedAt)
            .ToListAsync();

        var latestSubmissionByHomework = latestSubmissions
            .GroupBy(item => item.HomeworkAssignmentId)
            .ToDictionary(grouping => grouping.Key, grouping => grouping.First());

        return groupAssignments.Select(groupAssignment =>
        {
            var assignment = groupAssignment.HomeworkAssignment!;
            var dueDate = groupAssignment.DueDate ?? assignment.DueDate;
            latestSubmissionByHomework.TryGetValue(assignment.Id, out var latestSubmission);
            var teacherStatus = GetTeacherHomeworkStatus(
                assignment.RequiresSubmission,
                dueDate,
                latestSubmission);

            return new
            {
                HomeworkAssignmentId = assignment.Id,
                GroupHomeworkAssignmentId = groupAssignment.Id,
                assignment.Title,
                TopicId = assignment.CourseTopicId,
                TopicTitle = assignment.CourseTopic?.Title,
                assignment.MaxPoints,
                DueDate = dueDate,
                assignment.RequiresSubmission,
                assignment.IsRequired,
                assignment.CodeLanguage,
                Submission = new
                {
                    LatestSubmissionId = latestSubmission?.Id,
                    Status = latestSubmission?.Status.ToString(),
                    AttemptNumber = latestSubmission?.AttemptNumber,
                    SubmittedAt = latestSubmission?.SubmittedAt,
                    CheckedAt = latestSubmission?.CheckedAt,
                    PointsAwarded = latestSubmission?.PointsAwarded,
                    TeacherComment = latestSubmission?.TeacherComment
                },
                Computed = new
                {
                    TeacherStatus = teacherStatus,
                    IsOverdue = assignment.RequiresSubmission &&
                        latestSubmission == null &&
                        dueDate.HasValue &&
                        dueDate.Value < DateTime.UtcNow,
                    CanReview = assignment.RequiresSubmission &&
                        latestSubmission != null &&
                        (latestSubmission.Status == HomeworkSubmissionStatus.Submitted ||
                         latestSubmission.Status == HomeworkSubmissionStatus.NeedsRevision),
                    CanOfflineCheck = !assignment.RequiresSubmission
                }
            };
        }).ToList<object>();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> CreateGroup(Group group)
    {
        var currentTeacherId = GetCurrentTeacherId();
        var course = await _context.Courses
            .Include(c => c.CourseTeachers)
            .FirstOrDefaultAsync(c => c.Id == group.CourseId);

        if (course == null)
            return BadRequest("Курс не найден.");

        if (!course.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == currentTeacherId))
            return Forbid();

        if (group.TeacherId == 0)
            group.TeacherId = currentTeacherId;

        if (!course.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == group.TeacherId))
            return BadRequest("Преподаватель группы должен быть привязан к этому курсу.");

        if (!course.IsPublished && group.Status != GroupStatus.Draft)
            return BadRequest("Для неопубликованного курса можно создать только группу-черновик.");

        if (course.IsPublished &&
            group.Status != GroupStatus.Draft &&
            group.Status != GroupStatus.EnrollmentOpen)
        {
            return BadRequest("Для опубликованного курса можно создать группу в статусе черновика или открытого набора.");
        }

        NormalizeGroupDates(group);

        _context.Groups.Add(group);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetGroup), new { id = group.Id }, ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateGroup(int id, Group updatedGroup)
    {
        var group = await _context.Groups
            .Include(g => g.Course)
                .ThenInclude(c => c!.CourseTeachers)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Status == GroupStatus.InProgress ||
            group.Status == GroupStatus.Completed ||
            group.Status == GroupStatus.Archived)
        {
            return BadRequest("Нельзя редактировать группу в этом статусе.");
        }

        group.Name = updatedGroup.Name;
        NormalizeGroupDates(updatedGroup);
        group.StartDate = updatedGroup.StartDate;
        group.EndDate = updatedGroup.EndDate;

        if (updatedGroup.TeacherId != 0 && updatedGroup.TeacherId != group.TeacherId)
        {
            if (group.Course == null ||
                !group.Course.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == updatedGroup.TeacherId))
            {
                return BadRequest("Новый преподаватель группы должен быть привязан к этому курсу.");
            }

            group.TeacherId = updatedGroup.TeacherId;
        }

        // status не обновляем здесь, для этого есть отдельные методы
        group.MaxStudents = updatedGroup.MaxStudents;
        // GroupStudents не обновляем здесь, для этого будет отдельный эндпоинт

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/open-enrollment")]
    public async Task<IActionResult> OpenEnrollment(int id)
    {
        var group = await _context.Groups
            .Include(g => g.Course)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Course == null || !group.Course.IsPublished)
            return BadRequest("Нельзя открыть набор для неопубликованного курса.");

        if (group.Status != GroupStatus.Draft)
            return BadRequest("Открыть набор можно только для группы в статусе черновика.");

        group.Status = GroupStatus.EnrollmentOpen;

        await _context.SaveChangesAsync();

        return Ok(ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/close-enrollment")]
    public async Task<IActionResult> CloseEnrollment(int id)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Status != GroupStatus.EnrollmentOpen)
            return BadRequest("Закрыть набор можно только для группы с открытым набором.");

        group.Status = GroupStatus.EnrollmentClosed;

        await _context.SaveChangesAsync();

        return Ok(ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/start")]
    public async Task<IActionResult> StartGroup(int id)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Status != GroupStatus.EnrollmentClosed)
            return BadRequest("Начать обучение можно только после закрытия набора.");

        group.Status = GroupStatus.InProgress;

        await _context.SaveChangesAsync();

        return Ok(ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/complete")]
    public async Task<IActionResult> CompleteGroup(int id)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Status != GroupStatus.InProgress)
            return BadRequest("Завершить можно только группу, в которой идет обучение.");

        group.Status = GroupStatus.Completed;
        group.EndDate = DateTime.UtcNow;

        // переход всех активных учеников в статус completed
        var activeGroupStudents = await _context.GroupStudents
            .Where(gs => gs.GroupId == group.Id && gs.Status == GroupStudentStatus.Active)
            .ToListAsync();

        foreach (var groupStudent in activeGroupStudents)
        {
            groupStudent.Status = GroupStudentStatus.Completed;
        }

        await _context.SaveChangesAsync();

        foreach (var groupStudent in activeGroupStudents)
        {
            await _achievementService.CheckCompletedCourseAchievementsAsync(groupStudent.StudentId);
        }

        return Ok(ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/archive")]
    public async Task<IActionResult> ArchiveGroup(int id)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        if (group.Status != GroupStatus.Completed)
            return BadRequest("В архив можно перенести только завершённую группу.");

        group.Status = GroupStatus.Archived;

        await _context.SaveChangesAsync();

        return Ok(ToGroupResponse(group));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGroup(int id)
    {
        var group = await _context.Groups.FindAsync(id);

        if (group == null)
            return NotFound();

        if (!await CanCurrentTeacherManageGroupAsync(id))
            return Forbid();

        _context.Groups.Remove(group);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static object ToGroupResponse(Group group, bool includeStudents = false)
    {
        return new
        {
            group.Id,
            group.CourseId,
            group.TeacherId,
            group.Name,
            group.StartDate,
            group.EndDate,
            group.Status,
            group.MaxStudents,
            StudentsCount = group.GroupStudents.Count,
            Course = group.Course == null ? null : new
            {
                group.Course.Id,
                group.Course.Title,
                group.Course.Description,
                group.Course.AgeFrom,
                group.Course.AgeTo,
                group.Course.DifficultyLevel,
                group.Course.IsPublished
            },
            Teacher = group.Teacher == null ? null : new
            {
                group.Teacher.Id,
                group.Teacher.Name,
                group.Teacher.Surname,
                group.Teacher.Email,
                group.Teacher.Phone
            },
            GroupStudents = includeStudents
                ? group.GroupStudents
                    .OrderBy(groupStudent => groupStudent.JoinedAt)
                    .Select(groupStudent => new
                    {
                        groupStudent.Id,
                        groupStudent.GroupId,
                        groupStudent.StudentId,
                        groupStudent.JoinedAt,
                        groupStudent.Status,
                        Student = groupStudent.Student == null ? null : new
                        {
                            groupStudent.Student.Id,
                            groupStudent.Student.Name,
                            groupStudent.Student.Surname,
                            groupStudent.Student.Email,
                            groupStudent.Student.Phone
                        }
                    })
                : Enumerable.Empty<object>()
        };
    }

    private static void NormalizeGroupDates(Group group)
    {
        group.StartDate = DateTime.SpecifyKind(group.StartDate.Date, DateTimeKind.Utc);

        if (group.EndDate.HasValue)
            group.EndDate = DateTime.SpecifyKind(group.EndDate.Value.Date, DateTimeKind.Utc);
    }

    [HttpGet("{groupId:int}/xp-leaderboard")]
    public async Task<ActionResult<List<GroupXpLeaderboardStudentDto>>> GetXpLeaderboard(int groupId)
    {
        var groupExists = await _context.Groups
            .AnyAsync(group => group.Id == groupId);

        if (!groupExists)
            return NotFound("Группа не найдена.");

        var students = await _context.GroupStudents
            .Include(groupStudent => groupStudent.Student)
            .Where(groupStudent =>
                groupStudent.GroupId == groupId &&
                groupStudent.Student != null)
            .Select(groupStudent => new
            {
                StudentId = groupStudent.Student!.Id,
                StudentName = groupStudent.Student.Name,
                StudentSurname = groupStudent.Student.Surname,
                TotalXp = groupStudent.Student.TotalPoints
            })
            .OrderByDescending(student => student.TotalXp)
            .ThenBy(student => student.StudentSurname)
            .ThenBy(student => student.StudentName)
            .ToListAsync();

        var leaderboard = students
            .Select((student, index) => new GroupXpLeaderboardStudentDto
            {
                Rank = index + 1,
                StudentId = student.StudentId,
                StudentName = student.StudentName,
                StudentSurname = student.StudentSurname,
                TotalXp = student.TotalXp
            })
            .ToList();

        return Ok(leaderboard);
    }
}
