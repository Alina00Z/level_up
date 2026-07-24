using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CoursesController(AppDbContext context)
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

    private async Task<Course?> GetCourseWithDetailsAsync(int courseId, bool includeTopics = false)
    {
        IQueryable<Course> query = _context.Courses
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups);

        if (includeTopics)
        {
            query = query.Include(c => c.Topics);
        }

        return await query.FirstOrDefaultAsync(c => c.Id == courseId);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetCourses()
    {
        var courses = await _context.Courses
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups)
            .ToListAsync();

        return courses.Select(course => ToCourseResponse(course)).ToList();
    }

    [Authorize(Roles = "Teacher")]
    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<object>>> GetMyCourses()
    {
        var teacherId = GetCurrentTeacherId();

        var courses = await _context.Courses
            .Where(c => c.CourseTeachers.Any(ct => ct.TeacherId == teacherId))
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups)
            .Include(c => c.Topics)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return courses.Select(course => ToCourseResponse(course, includeTopics: true)).ToList();
    }

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<object>>> GetPublicCourses()
    {
        var courses = await _context.Courses
            .Where(c => c.IsPublished)
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups)
            .ToListAsync();

        return courses.Select(course => ToCourseResponse(course)).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetCourse(int id)
    {
        var course = await _context.Courses
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups)
            .Include(c => c.Topics)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null)
            return NotFound();

        return ToCourseResponse(course, includeTopics: true);
    }

    [HttpGet("public/{id}")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> GetPublicCourse(int id)
    {
        var course = await _context.Courses
            .Where(c => c.IsPublished)
            .Include(c => c.CourseTeachers)
                .ThenInclude(ct => ct.Teacher)
            .Include(c => c.Groups)
            .Include(c => c.Topics)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null)
            return NotFound();

        return ToCourseResponse(course, includeTopics: true);
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost]
    public async Task<ActionResult<object>> CreateCourse(CourseRequest request)
    {
        var teacherId = GetCurrentTeacherId();

        var teacherExists = await _context.Teachers.AnyAsync(t => t.Id == teacherId);

        if (!teacherExists)
            return BadRequest("Преподаватель не найден.");

        var course = new Course
        {
            Title = request.Title,
            Description = request.Description,
            AgeFrom = request.AgeFrom,
            AgeTo = request.AgeTo,
            DifficultyLevel = request.DifficultyLevel,
            CreatedAt = DateTime.UtcNow,
            IsPublished = false,
            PublishedAt = null
        };

        course.CourseTeachers.Add(new CourseTeacher
        {
            TeacherId = teacherId,
            AddedAt = DateTime.UtcNow
        });

        _context.Courses.Add(course);
        await _context.SaveChangesAsync();

        var createdCourse = await GetCourseWithDetailsAsync(course.Id);

        return CreatedAtAction(
            nameof(GetCourse),
            new { id = course.Id },
            ToCourseResponse(createdCourse ?? course));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCourse(int id, CourseRequest updatedCourse)
    {
        var course = await _context.Courses.FindAsync(id);

        if (course == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(id, GetCurrentTeacherId()))
            return Forbid();

        course.Title = updatedCourse.Title;
        course.Description = updatedCourse.Description;
        course.AgeFrom = updatedCourse.AgeFrom;
        course.AgeTo = updatedCourse.AgeTo;
        course.DifficultyLevel = updatedCourse.DifficultyLevel;
        // isPublished и PublishedAt не обновляем здесь, для этого есть отдельные методы

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/publish")]
    public async Task<IActionResult> PublishCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);

        if (course == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(id, GetCurrentTeacherId()))
            return Forbid();

        if (course.IsPublished)
            return BadRequest("Курс уже опубликован.");

        course.IsPublished = true;
        course.PublishedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var updatedCourse = await GetCourseWithDetailsAsync(id);

        return Ok(ToCourseResponse(updatedCourse ?? course));
    }

    [Authorize(Roles = "Teacher")]
    [HttpPatch("{id}/unpublish")]
    public async Task<IActionResult> UnpublishCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);

        if (course == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(id, GetCurrentTeacherId()))
            return Forbid();

        course.IsPublished = false;
        course.PublishedAt = null;

        await _context.SaveChangesAsync();

        var updatedCourse = await GetCourseWithDetailsAsync(id);

        return Ok(ToCourseResponse(updatedCourse ?? course));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        var course = await _context.Courses.FindAsync(id);

        if (course == null)
            return NotFound();

        if (!await IsCourseTeacherAsync(id, GetCurrentTeacherId()))
            return Forbid();

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}/teachers")]
    public async Task<ActionResult<IEnumerable<object>>> GetCourseTeachers(int id)
    {
        var courseExists = await _context.Courses.AnyAsync(c => c.Id == id);

        if (!courseExists)
            return NotFound("Курс не найден.");

        var teachers = await _context.CourseTeachers
            .Where(courseTeacher => courseTeacher.CourseId == id)
            .Include(courseTeacher => courseTeacher.Teacher)
            .OrderBy(courseTeacher => courseTeacher.AddedAt)
            .Select(courseTeacher => new
            {
                courseTeacher.Teacher!.Id,
                courseTeacher.Teacher.Name,
                courseTeacher.Teacher.Surname,
                courseTeacher.Teacher.Email,
                courseTeacher.Teacher.Phone,
                courseTeacher.AddedAt
            })
            .ToListAsync();

        return teachers;
    }

    [Authorize(Roles = "Teacher")]
    [HttpPost("{id}/teachers/{teacherId}")]
    public async Task<ActionResult<object>> AddTeacherToCourse(int id, int teacherId)
    {
        var currentTeacherId = GetCurrentTeacherId();

        if (!await IsCourseTeacherAsync(id, currentTeacherId))
            return Forbid();

        var teacherExists = await _context.Teachers.AnyAsync(t => t.Id == teacherId);

        if (!teacherExists)
            return BadRequest("Преподаватель не найден.");

        var alreadyAdded = await IsCourseTeacherAsync(id, teacherId);

        if (alreadyAdded)
            return BadRequest("Этот преподаватель уже добавлен к курсу.");

        var courseTeacher = new CourseTeacher
        {
            CourseId = id,
            TeacherId = teacherId,
            AddedAt = DateTime.UtcNow
        };

        _context.CourseTeachers.Add(courseTeacher);
        await _context.SaveChangesAsync();

        var course = await GetCourseWithDetailsAsync(id, includeTopics: true);

        return Ok(ToCourseResponse(course!));
    }

    [Authorize(Roles = "Teacher")]
    [HttpDelete("{id}/teachers/{teacherId}")]
    public async Task<IActionResult> RemoveTeacherFromCourse(int id, int teacherId)
    {
        var currentTeacherId = GetCurrentTeacherId();

        if (!await IsCourseTeacherAsync(id, currentTeacherId))
            return Forbid();

        var courseTeachersCount = await _context.CourseTeachers
            .CountAsync(courseTeacher => courseTeacher.CourseId == id);

        if (courseTeachersCount <= 1)
            return BadRequest("Нельзя удалить последнего преподавателя курса.");

        var courseTeacher = await _context.CourseTeachers
            .FirstOrDefaultAsync(ct => ct.CourseId == id && ct.TeacherId == teacherId);

        if (courseTeacher == null)
            return NotFound("Преподаватель курса не найден.");

        _context.CourseTeachers.Remove(courseTeacher);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static object ToCourseResponse(Course course, bool includeTopics = false)
    {
        var mainCourseTeacher = course.CourseTeachers
            .OrderBy(courseTeacher => courseTeacher.AddedAt)
            .FirstOrDefault();
        var mainTeacher = mainCourseTeacher?.Teacher;

        return new
        {
            course.Id,
            course.Title,
            course.Description,
            course.AgeFrom,
            course.AgeTo,
            course.DifficultyLevel,
            TeacherId = mainCourseTeacher?.TeacherId,
            course.CreatedAt,
            course.IsPublished,
            course.PublishedAt,
            Teacher = mainTeacher == null ? null : new
            {
                mainTeacher.Id,
                mainTeacher.Name,
                mainTeacher.Surname,
                mainTeacher.Email,
                mainTeacher.Phone
            },
            Teachers = course.CourseTeachers
                .OrderBy(courseTeacher => courseTeacher.AddedAt)
                .Where(courseTeacher => courseTeacher.Teacher != null)
                .Select(courseTeacher => new
                {
                    courseTeacher.Teacher!.Id,
                    courseTeacher.Teacher.Name,
                    courseTeacher.Teacher.Surname,
                    courseTeacher.Teacher.Email,
                    courseTeacher.Teacher.Phone,
                    courseTeacher.AddedAt
                }),
            Groups = course.Groups
                .OrderBy(group => group.StartDate)
                .Select(group => new
                {
                    group.Id,
                    group.CourseId,
                    group.TeacherId,
                    group.Name,
                    group.StartDate,
                    group.EndDate,
                    group.Status,
                    group.MaxStudents
                }),
            Topics = includeTopics
                ? course.Topics
                    .Where(topic => topic.ParentTopicId == null)
                    .OrderBy(topic => topic.OrderIndex)
                    .Select(topic => new
                    {
                        topic.Id,
                        topic.CourseId,
                        topic.ParentTopicId,
                        topic.Title,
                        topic.Description,
                        topic.OrderIndex,
                        topic.BasePoints,
                        topic.CompletionRule,
                        topic.LessonStudentText,
                        Subtopics = course.Topics
                            .Where(subtopic => subtopic.ParentTopicId == topic.Id)
                            .OrderBy(subtopic => subtopic.OrderIndex)
                            .Select(subtopic => new
                            {
                                subtopic.Id,
                                subtopic.CourseId,
                                subtopic.ParentTopicId,
                                subtopic.Title,
                                subtopic.Description,
                                subtopic.OrderIndex,
                                subtopic.BasePoints,
                                subtopic.CompletionRule,
                                subtopic.LessonStudentText
                            })
                    })
                : Enumerable.Empty<object>()
        };
    }

    public class CourseRequest
    {
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int AgeFrom { get; set; }

        public int AgeTo { get; set; }

        public int DifficultyLevel { get; set; } = 1;
    }
}
