namespace backend.DTOs.Groups;

public class GroupXpLeaderboardStudentDto
{
    public int Rank { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentSurname { get; set; } = string.Empty;
    public int TotalXp { get; set; }
}