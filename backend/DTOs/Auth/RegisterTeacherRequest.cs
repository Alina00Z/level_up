namespace backend.DTOs.Auth;

public class RegisterTeacherRequest
{
    public string Name { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}