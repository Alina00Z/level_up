using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TeachersController : ControllerBase
{
    private readonly AppDbContext _context;

    public TeachersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetTeachers()
    {
        var teachers = await _context.Teachers
            .Include(t => t.CourseTeachers)
                .ThenInclude(ct => ct.Course)
            .Include(t => t.Groups)
            .ToListAsync();

        return teachers.Select(ToTeacherResponse).ToList();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<object>> GetTeacher(int id)
    {
        var teacher = await _context.Teachers
            .Include(t => t.CourseTeachers)
                .ThenInclude(ct => ct.Course)
            .Include(t => t.Groups)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (teacher == null)
            return NotFound();

        return ToTeacherResponse(teacher);
    }

    [HttpPost]
    public async Task<ActionResult<Teacher>> CreateTeacher(Teacher teacher)
    {
        teacher.CreatedAt = DateTime.UtcNow;

        _context.Teachers.Add(teacher);

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTeacher), new { id = teacher.Id }, teacher);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTeacher(int id, Teacher updatedTeacher)
    {
        var teacher = await _context.Teachers.FindAsync(id);

        if (teacher == null)
            return NotFound();

        teacher.Name = updatedTeacher.Name;
        teacher.Surname = updatedTeacher.Surname;
        teacher.Email = updatedTeacher.Email;
        teacher.Phone = updatedTeacher.Phone;
        // PasswordHash не обновляем здесь, для этого есть отдельный метод
        // CourseTeachers и Groups не обновляем здесь, для этого есть отдельные методы

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static object ToTeacherResponse(Teacher teacher)
    {
        return new
        {
            teacher.Id,
            teacher.Name,
            teacher.Surname,
            teacher.Email,
            teacher.Phone,
            teacher.CreatedAt,
            Courses = teacher.CourseTeachers
                .OrderBy(courseTeacher => courseTeacher.AddedAt)
                .Where(courseTeacher => courseTeacher.Course != null)
                .Select(courseTeacher => new
                {
                    courseTeacher.Course!.Id,
                    courseTeacher.Course.Title,
                    courseTeacher.Course.Description,
                    courseTeacher.Course.AgeFrom,
                    courseTeacher.Course.AgeTo,
                    courseTeacher.Course.DifficultyLevel,
                    courseTeacher.Course.IsPublished,
                    courseTeacher.AddedAt
                }),
            Groups = teacher.Groups
                .OrderBy(group => group.StartDate)
                .Select(group => new
                {
                    group.Id,
                    group.CourseId,
                    group.Name,
                    group.StartDate,
                    group.EndDate,
                    group.Status,
                    group.MaxStudents
                })
        };
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTeacher(int id)
    {
        var teacher = await _context.Teachers.FindAsync(id);

        if (teacher == null)
            return NotFound();

        _context.Teachers.Remove(teacher);

        await _context.SaveChangesAsync();

        return NoContent();
    }
}
