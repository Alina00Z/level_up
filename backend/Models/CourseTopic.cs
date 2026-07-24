using backend.Enums;

namespace backend.Models;
public class CourseTopic
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public int? RoadmapSectionId { get; set; }

    public int? ParentTopicId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int OrderIndex { get; set; }

    public int BasePoints { get; set; } = 0;

    public TopicCompletionRule CompletionRule { get; set; } = TopicCompletionRule.Attendance;
    public string? LessonTeacherText { get; set; }
    public string? LessonStudentText { get; set; }

    public Course? Course { get; set; }

    public RoadmapSection? RoadmapSection { get; set; }

    public CourseTopic? ParentTopic { get; set; }

    public ICollection<CourseTopic> Subtopics { get; set; } = new List<CourseTopic>();
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
    public ICollection<HomeworkAssignment> HomeworkAssignments { get; set; } = new List<HomeworkAssignment>();
    public ICollection<StudentTopicProgress> StudentProgresses { get; set; } = new List<StudentTopicProgress>();
    public ICollection<StudentTopicNote> StudentNotes { get; set; } = new List<StudentTopicNote>();
}
