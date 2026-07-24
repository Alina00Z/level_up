namespace backend.DTOs.Auth;

public class RegisterStudentRequest
{
    public string Name { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    public DateTime BirthDate { get; set; }

    public string? Email { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}