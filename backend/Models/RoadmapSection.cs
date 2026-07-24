namespace backend.Models;

public class RoadmapSection
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int OrderIndex { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Course? Course { get; set; }
    public ICollection<CourseTopic> CourseTopics { get; set; } = new List<CourseTopic>();
}
