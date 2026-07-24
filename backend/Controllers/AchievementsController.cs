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
public class AchievementsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AchievementService _achievementService;

    public AchievementsController(AppDbContext context, AchievementService achievementService)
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

    private async Task<bool> CanCurrentTeacherManageCourseAsync(int courseId)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        return await _context.CourseTeachers
            .AnyAsync(courseTeacher =>
                courseTeacher.CourseId == courseId &&
                courseTeacher.TeacherId == teacherId);
    }

    private async Task<bool> CanCurrentTeacherManageStudentAsync(int studentId, int? courseId = null)
    {
        if (!User.IsInRole("Teacher"))
            return false;

        var teacherId = GetCurrentUserId();

        var query = _context.GroupStudents
            .Where(groupStudent =>
                groupStudent.StudentId == studentId &&
                (groupStudent.Group!.TeacherId == teacherId ||
                 groupStudent.Group.Course!.CourseTeachers.Any(courseTeacher => courseTeacher.TeacherId == teacherId)));

        if (courseId.HasValue)
        {
            query = query.Where(groupStudent => groupStudent.Group!.CourseId == courseId.Value);
        }

        return await query.AnyAsync();
    }

    private async Task<bool> CanCurrentUserViewStudentAsync(int studentId)
    {
        return IsCurrentStudent(studentId) ||
               await CanCurrentTeacherManageStudentAsync(studentId);
    }

    private async Task<bool> CanCurrentTeacherManageAchievementAsync(Achievement achievement)
    {
        return !achievement.CourseId.HasValue ||
               await CanCurrentTeacherManageCourseAsync(achievement.CourseId.Value);
    }

    private static object ToTeacherResponse(Teacher teacher)
    {
        return new
        {
            teacher.Id,
            teacher.Name,
            teacher.Surname,
            teacher.Email,
            teacher.Phone
        };
    }

    private static object ToCourseResponse(Course course)
    {
        return new
        {
            course.Id,
            course.Title
        };
    }

    private static object ToAchievementResponse(Achievement achievement)
    {
        return new
        {
            achievement.Id,
            achievement.Title,
            achievement.Description,
            achievement.Icon,
            achievement.IsManual,
            achievement.ConditionType,
            ConditionTypeName = achievement.ConditionType?.ToString(),
            achievement.RequiredValue,
            achievement.CourseId,
            Course = achievement.Course == null ? null : ToCourseResponse(achievement.Course),
            achievement.IsActive,
            achievement.CreatedAt,
            achievement.UpdatedAt
        };
    }

    private static object ToStudentAchievementResponse(StudentAchievement studentAchievement)
    {
        return new
        {
            studentAchievement.Id,
            studentAchievement.StudentId,
            studentAchievement.AchievementId,
            studentAchievement.CourseId,
            Course = studentAchievement.Course == null ? null : ToCourseResponse(studentAchievement.Course),
            studentAchievement.EarnedAt,
            studentAchievement.Comment,
            Achievement = studentAchievement.Achievement == null
                ? null
                : ToAchievementResponse(studentAchievement.Achievement)
        };
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetAchievements()
    {
        var achievements = await _context.Achievements
            .Include(achievement => achievement.Course)
            .OrderBy(achievement => achievement.Id)
            .ToListAsync();

        return achievements.Select(ToAchievementResponse).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetAchievement(int id)
    {
        var achievement = await _context.Achievements
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (achievement == null)
            return NotFound("Достижение не найдено.");

        return ToAchievementResponse(achievement);
    }

    [HttpGet("student/{studentId}")]
    [HttpGet("/api/students/{studentId}/achievements")]
    public async Task<ActionResult<IEnumerable<object>>> GetStudentAchievements(int studentId)
    {
        if (!await CanCurrentUserViewStudentAsync(studentId))
            return Forbid();

        var studentExists = await _context.Students.AnyAsync(student => student.Id == studentId);

        if (!studentExists)
            return NotFound("Ученик не найден.");

        var studentAchievements = await _context.StudentAchievements
            .Include(studentAchievement => studentAchievement.Achievement)
                .ThenInclude(achievement => achievement!.Course)
            .Include(studentAchievement => studentAchievement.Course)
            .Where(studentAchievement => studentAchievement.StudentId == studentId)
            .OrderByDescending(studentAchievement => studentAchievement.EarnedAt)
            .ToListAsync();

        return studentAchievements.Select(ToStudentAchievementResponse).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> CreateAchievement(AchievementRequest request)
    {
        var validationError = await ValidateAchievementRequestAsync(request);

        if (validationError != null)
            return BadRequest(validationError);

        var achievement = new Achievement
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim(),
            IsManual = request.IsManual,
            ConditionType = request.IsManual ? null : request.ConditionType,
            RequiredValue = request.IsManual ? null : Math.Max(1, request.RequiredValue ?? 1),
            CourseId = request.CourseId,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Achievements.Add(achievement);
        await _context.SaveChangesAsync();
        await _context.Entry(achievement).Reference(item => item.Course).LoadAsync();

        return CreatedAtAction(nameof(GetAchievement), new { id = achievement.Id }, ToAchievementResponse(achievement));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<ActionResult<object>> UpdateAchievement(int id, AchievementRequest request)
    {
        var achievement = await _context.Achievements
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (achievement == null)
            return NotFound("Достижение не найдено.");

        if (!await CanCurrentTeacherManageAchievementAsync(achievement))
            return Forbid();

        var validationError = await ValidateAchievementRequestAsync(request);

        if (validationError != null)
            return BadRequest(validationError);

        achievement.Title = request.Title.Trim();
        achievement.Description = request.Description.Trim();
        achievement.Icon = string.IsNullOrWhiteSpace(request.Icon) ? null : request.Icon.Trim();
        achievement.IsManual = request.IsManual;
        achievement.ConditionType = request.IsManual ? null : request.ConditionType;
        achievement.RequiredValue = request.IsManual ? null : Math.Max(1, request.RequiredValue ?? 1);
        achievement.CourseId = request.CourseId;
        achievement.IsActive = request.IsActive;
        achievement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _context.Entry(achievement).Reference(item => item.Course).LoadAsync();

        return Ok(ToAchievementResponse(achievement));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/deactivate")]
    public async Task<ActionResult<object>> DeactivateAchievement(int id)
    {
        var achievement = await _context.Achievements
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (achievement == null)
            return NotFound("Достижение не найдено.");

        if (!await CanCurrentTeacherManageAchievementAsync(achievement))
            return Forbid();

        achievement.IsActive = false;
        achievement.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(ToAchievementResponse(achievement));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/activate")]
    public async Task<ActionResult<object>> ActivateAchievement(int id)
    {
        var achievement = await _context.Achievements
            .Include(item => item.Course)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (achievement == null)
            return NotFound("Достижение не найдено.");

        if (!await CanCurrentTeacherManageAchievementAsync(achievement))
            return Forbid();

        achievement.IsActive = true;
        achievement.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(ToAchievementResponse(achievement));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAchievement(int id)
    {
        var achievement = await _context.Achievements
            .FirstOrDefaultAsync(item => item.Id == id);

        if (achievement == null)
            return NotFound("Достижение не найдено.");

        if (!await CanCurrentTeacherManageAchievementAsync(achievement))
            return Forbid();

        var hasGrants = await _context.StudentAchievements
            .AnyAsync(item => item.AchievementId == id);

        if (hasGrants)
        {
            achievement.IsActive = false;
            achievement.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _context.Achievements.Remove(achievement);
        }

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("grant")]
    public async Task<ActionResult<object>> GrantAchievement(GrantAchievementRequest request)
    {
        return await GrantAchievementToStudent(request.StudentId, request.AchievementId, request);
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("/api/students/{studentId}/achievements/{achievementId}/grant")]
    public async Task<ActionResult<object>> GrantAchievementByRoute(
        int studentId,
        int achievementId,
        GrantAchievementRequest request)
    {
        request.StudentId = studentId;
        request.AchievementId = achievementId;

        return await GrantAchievementToStudent(studentId, achievementId, request);
    }

    private async Task<ActionResult<object>> GrantAchievementToStudent(
        int studentId,
        int achievementId,
        GrantAchievementRequest request)
    {
        var achievement = await _context.Achievements
            .FirstOrDefaultAsync(item => item.Id == achievementId && item.IsActive);

        if (achievement == null)
            return NotFound("Активное достижение не найдено.");

        if (!achievement.IsManual)
            return BadRequest("Вручную можно выдавать только ручные достижения.");

        var effectiveCourseId = achievement.CourseId ?? request.CourseId;

        if (!await CanCurrentTeacherManageStudentAsync(studentId, effectiveCourseId))
            return Forbid();

        if (effectiveCourseId.HasValue && !await CanCurrentTeacherManageCourseAsync(effectiveCourseId.Value))
            return Forbid();

        var studentAchievement = await _achievementService.GrantAchievementAsync(
            studentId,
            achievementId,
            effectiveCourseId,
            request.Comment);

        if (studentAchievement == null)
            return BadRequest("Это достижение уже выдано ученику или ученик не связан с курсом.");

        studentAchievement = await _context.StudentAchievements
            .Include(item => item.Achievement)
                .ThenInclude(item => item!.Course)
            .Include(item => item.Course)
            .FirstAsync(item => item.Id == studentAchievement.Id);

        return Ok(ToStudentAchievementResponse(studentAchievement));
    }

    private async Task<string?> ValidateAchievementRequestAsync(AchievementRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return "Название достижения обязательно.";

        if (string.IsNullOrWhiteSpace(request.Description))
            return "Описание достижения обязательно.";

        if (string.IsNullOrWhiteSpace(request.Icon))
            return "Иконка достижения обязательна.";

        if (!request.IsManual)
        {
            if (request.ConditionType == null)
                return "Для автоматического достижения нужно выбрать условие.";

            if (request.ConditionType == AchievementConditionType.Manual)
                return "Для ручного достижения используйте переключатель ручной выдачи.";

            if (request.RequiredValue == null || request.RequiredValue < 1)
                return "Значение условия должно быть больше нуля.";

            if (!Enum.IsDefined(typeof(AchievementConditionType), request.ConditionType))
                return "Неизвестный тип условия достижения.";
        }

        if (request.CourseId.HasValue)
        {
            var courseExists = await _context.Courses.AnyAsync(course => course.Id == request.CourseId.Value);

            if (!courseExists)
                return "Курс не найден.";

            if (!await CanCurrentTeacherManageCourseAsync(request.CourseId.Value))
                return "Достижение для курса может создать только преподаватель этого курса.";
        }

        return null;
    }

    public class AchievementRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public bool IsManual { get; set; } = false;
        public AchievementConditionType? ConditionType { get; set; }
        public int? RequiredValue { get; set; }
        public int? CourseId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class GrantAchievementRequest
    {
        public int StudentId { get; set; }
        public int AchievementId { get; set; }
        public int? CourseId { get; set; }
        public string? Comment { get; set; }
    }
}
