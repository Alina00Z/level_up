using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using backend.Data;
using backend.DTOs.Auth;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    private static object ToStudentAuthResponse(Student student, string token, string message)
    {
        var level = StudentLevelService.GetLevelByPoints(student.TotalPoints);
        var requiredPointsForNextLevel = StudentLevelService.GetRequiredPointsForNextLevel(level);

        return new
        {
            token,
            message,
            role = "Student",
            student.Id,
            student.Name,
            student.Surname,
            student.Phone,
            student.Email,
            Points = student.TotalPoints,
            student.TotalPoints,
            Level = level,
            ProgressToNextLevel = StudentLevelService.GetProgressToNextLevel(student.TotalPoints, level),
            RequiredPointsForNextLevel = requiredPointsForNextLevel,
            PointsToNextLevel = Math.Max(0, requiredPointsForNextLevel - student.TotalPoints),
            student.BirthDate,
            student.IsActive
        };
    }

    [HttpPost("register-student")]
    public async Task<IActionResult> RegisterStudent(RegisterStudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest("Телефон обязателен.");

        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Пароль обязателен.");

        var phoneExists = await _context.Students
            .AnyAsync(s => s.Phone == request.Phone);

        if (phoneExists)
            return BadRequest("Ученик с таким телефоном уже существует.");

        var student = new Student
        {
            Name = request.Name,
            Surname = request.Surname,
            BirthDate = DateTime.SpecifyKind(request.BirthDate.Date, DateTimeKind.Utc),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email,
            Phone = request.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            TotalPoints = 0,
            Level = 1,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Students.Add(student);
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(student.Id, student.Name, student.Surname, "Student");

        return Ok(ToStudentAuthResponse(student, token, "Ученик зарегистрирован."));
    }

    [HttpPost("register-teacher")]
    public async Task<IActionResult> RegisterTeacher(RegisterTeacherRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest("Телефон обязателен.");

        if (string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Пароль обязателен.");

        var phoneExists = await _context.Teachers
            .AnyAsync(t => t.Phone == request.Phone);

        if (phoneExists)
            return BadRequest("Преподаватель с таким телефоном уже существует.");

        var teacher = new Teacher
        {
            Name = request.Name,
            Surname = request.Surname,
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email,
            Phone = request.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow
        };

        _context.Teachers.Add(teacher);
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(teacher.Id, teacher.Name, teacher.Surname, "Teacher");

        return Ok(new
        {
            token,
            message = "Преподаватель зарегистрирован.",
            role = "Teacher",
            teacher.Id,
            teacher.Name,
            teacher.Surname,
            teacher.Phone,
            teacher.Email
        });
    }

    [HttpPost("student-login")]
    public async Task<IActionResult> StudentLogin(LoginRequest request)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Phone == request.Phone);

        if (student == null || string.IsNullOrEmpty(student.PasswordHash))
            return Unauthorized("Неверный телефон или пароль.");

        if (!student.IsActive)
            return Unauthorized("Учетная запись ученика неактивна.");

        var passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash);

        if (!passwordValid)
            return Unauthorized("Неверный телефон или пароль.");

        var token = GenerateJwtToken(student.Id, student.Name, student.Surname, "Student");

        return Ok(ToStudentAuthResponse(student, token, "Вход выполнен."));
    }

    [HttpPost("teacher-login")]
    public async Task<IActionResult> TeacherLogin(LoginRequest request)
    {
        var teacher = await _context.Teachers
            .FirstOrDefaultAsync(t => t.Phone == request.Phone);

        if (teacher == null || string.IsNullOrEmpty(teacher.PasswordHash))
            return Unauthorized("Неверный телефон или пароль.");

        var passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, teacher.PasswordHash);

        if (!passwordValid)
            return Unauthorized("Неверный телефон или пароль.");

        var token = GenerateJwtToken(teacher.Id, teacher.Name, teacher.Surname, "Teacher");

        return Ok(new
        {
            token,
            message = "Вход выполнен.",
            role = "Teacher",
            teacher.Id,
            teacher.Name,
            teacher.Surname,
            teacher.Phone,
            teacher.Email
        });
    }

    private string GenerateJwtToken(int id, string name, string surname, string role)
    {
        var jwtKey = _configuration["Jwt:Key"];
        var jwtIssuer = _configuration["Jwt:Issuer"];
        var jwtAudience = _configuration["Jwt:Audience"];

        if (string.IsNullOrWhiteSpace(jwtKey))
            throw new InvalidOperationException("JWT Key is not configured.");

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Name, $"{name} {surname}"),
            new Claim(ClaimTypes.Role, role),
            new Claim("name", name),
            new Claim("surname", surname)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
