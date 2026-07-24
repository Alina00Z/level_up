using System.ComponentModel.DataAnnotations;

namespace backend.Models;

public class Course
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Range(1, 18)]
    public int AgeFrom { get; set; }

    [Range(1, 18)]
    public int AgeTo { get; set; }

    [Range(1, 5)]
    public int DifficultyLevel { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsPublished { get; set; } = false;

    public DateTime? PublishedAt { get; set; }

    public ICollection<Group> Groups { get; set; } = new List<Group>();

    public ICollection<CourseTopic> Topics { get; set; } = new List<CourseTopic>();

    public ICollection<RoadmapSection> RoadmapSections { get; set; } = new List<RoadmapSection>();

    public ICollection<CourseTeacher> CourseTeachers { get; set; } = new List<CourseTeacher>();
}
