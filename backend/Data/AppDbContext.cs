using backend.Enums;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<RoadmapSection> RoadmapSections => Set<RoadmapSection>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupStudent> GroupStudents => Set<GroupStudent>();
    public DbSet<CourseTopic> CourseTopics => Set<CourseTopic>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<CourseTeacher> CourseTeachers => Set<CourseTeacher>();
    public DbSet<StudentPointTransaction> StudentPointTransactions => Set<StudentPointTransaction>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<StudentAchievement> StudentAchievements => Set<StudentAchievement>();
    public DbSet<HomeworkAssignment> HomeworkAssignments => Set<HomeworkAssignment>();
    public DbSet<GroupHomeworkAssignment> GroupHomeworkAssignments => Set<GroupHomeworkAssignment>();
    public DbSet<HomeworkSubmission> HomeworkSubmissions => Set<HomeworkSubmission>();
    public DbSet<HomeworkSubmissionVersion> HomeworkSubmissionVersions => Set<HomeworkSubmissionVersion>();
    public DbSet<StudentTopicProgress> StudentTopicProgresses => Set<StudentTopicProgress>();
    public DbSet<StudentTopicNote> StudentTopicNotes => Set<StudentTopicNote>();

    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Teacher>(entity =>
        {
            entity.ToTable("Teachers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Surname)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Email)
                .HasMaxLength(150);

            entity.Property(x => x.Phone)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasIndex(x => x.Phone)
                .IsUnique();

            entity.Property(x => x.PasswordHash)
                .HasMaxLength(500);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasIndex(x => x.Email)
                .HasFilter("\"Email\" IS NOT NULL");
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Surname)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(x => x.Email)
                .HasMaxLength(150);

            entity.Property(x => x.Phone)
                .IsRequired()
                .HasMaxLength(30);

            entity.HasIndex(x => x.Phone)
                .IsUnique();

            entity.Property(x => x.PasswordHash)
                .HasMaxLength(500);

            entity.Property(x => x.TotalPoints)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(x => x.Level)
                .IsRequired()
                .HasDefaultValue(1);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.HasIndex(x => x.Email)
                .HasFilter("\"Email\" IS NOT NULL");
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses", table =>
            {
                table.HasCheckConstraint(
                    "CK_Courses_DifficultyLevel_Range",
                    "\"DifficultyLevel\" >= 1 AND \"DifficultyLevel\" <= 5");

                table.HasCheckConstraint(
                    "CK_Courses_Age_Range",
                    "\"AgeFrom\" >= 1 AND \"AgeTo\" <= 100 AND \"AgeFrom\" <= \"AgeTo\"");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.AgeFrom)
                .IsRequired();

            entity.Property(x => x.AgeTo)
                .IsRequired();

            entity.Property(x => x.DifficultyLevel)
                .IsRequired()
                .HasDefaultValue(1);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.IsPublished)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.PublishedAt);

        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.ToTable("Groups");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.StartDate)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .HasDefaultValue(GroupStatus.Draft)
                .IsRequired();

            entity.Property(x => x.MaxStudents)
                .IsRequired();

            entity.HasOne(x => x.Course)
                .WithMany(c => c.Groups)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Teacher)
                .WithMany(t => t.Groups)
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GroupStudent>(entity =>
        {
            entity.ToTable("GroupStudents");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.JoinedAt)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .HasDefaultValue(GroupStudentStatus.Active)
                .IsRequired();

            entity.HasOne(x => x.Group)
                .WithMany(g => g.GroupStudents)
                .HasForeignKey(x => x.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Student)
                .WithMany(s => s.GroupStudents)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.GroupId, x.StudentId })
                .IsUnique();
        });


        modelBuilder.Entity<CourseTopic>(entity =>
        {
            entity.ToTable("CourseTopics");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.BasePoints)
                .HasDefaultValue(0);

            entity.Property(x => x.CompletionRule)
                .HasConversion<int>()
                .HasDefaultValue(TopicCompletionRule.HomeworkAndAttendance)
                .IsRequired();

            entity.Property(x => x.LessonTeacherText)
                .HasMaxLength(16000);

            entity.Property(x => x.LessonStudentText)
                .HasMaxLength(16000);

            entity.HasOne(x => x.RoadmapSection)
                .WithMany(x => x.CourseTopics)
                .HasForeignKey(x => x.RoadmapSectionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Course)
                .WithMany(c => c.Topics)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.ParentTopic)
                .WithMany(x => x.Subtopics)
                .HasForeignKey(x => x.ParentTopicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoadmapSection>(entity =>
        {
            entity.ToTable("RoadmapSections");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.Icon)
                .HasMaxLength(80);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasOne(x => x.Course)
                .WithMany(x => x.RoadmapSections)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.CourseId, x.OrderIndex });
        });

        modelBuilder.Entity<StudentTopicProgress>(entity =>
        {
            entity.ToTable("StudentTopicProgresses");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.IsCompleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.AttendanceCompleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.HomeworkCompleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.IsManuallyCompleted)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.MasteryLevel)
                .IsRequired()
                .HasDefaultValue(StudentTopicMasteryLevel.NotStarted);

            entity.Property(x => x.ManualComment)
                .HasMaxLength(1000);

            entity.Property(x => x.UpdatedAt)
                .IsRequired();

            entity.HasOne(x => x.Student)
                .WithMany(s => s.TopicProgresses)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.CourseTopic)
                .WithMany(t => t.StudentProgresses)
                .HasForeignKey(x => x.CourseTopicId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.StudentId, x.CourseTopicId })
                .IsUnique();
        });

        modelBuilder.Entity<StudentTopicNote>(entity =>
        {
            entity.ToTable("StudentTopicNotes");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Content)
                .HasMaxLength(16000);

            entity.Property(x => x.Notes)
                .HasMaxLength(16000);

            entity.Property(x => x.UnderstoodText)
                .HasMaxLength(8000);

            entity.Property(x => x.DifficultText)
                .HasMaxLength(8000);

            entity.Property(x => x.UpdatedAt)
                .IsRequired();

            entity.HasOne(x => x.Student)
                .WithMany(s => s.TopicNotes)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.CourseTopic)
                .WithMany(t => t.StudentNotes)
                .HasForeignKey(x => x.CourseTopicId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.StudentId, x.CourseTopicId })
                .IsUnique();
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.ToTable("Sessions", table =>
            {
                table.HasCheckConstraint(
                    "CK_Sessions_Time_Range",
                    "\"EndTime\" > \"StartTime\"");
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.StartTime)
                .IsRequired();

            entity.Property(x => x.EndTime)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .HasDefaultValue(SessionStatus.Planned)
                .IsRequired();

            entity.HasOne(x => x.Group)
                .WithMany(g => g.Sessions)
                .HasForeignKey(x => x.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.CourseTopic)
                .WithMany(t => t.Sessions)
                .HasForeignKey(x => x.CourseTopicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Teacher)
                .WithMany(t => t.Sessions)
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.ToTable("Attendances");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.Comment)
                .HasMaxLength(500);

            entity.Property(x => x.MarkedAt)
                .IsRequired();

            entity.HasOne(x => x.Session)
                .WithMany(s => s.Attendances)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Student)
                .WithMany(s => s.Attendances)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.SessionId, x.StudentId })
                .IsUnique();
        });

        modelBuilder.Entity<CourseTeacher>(entity =>
        {
            entity.ToTable("CourseTeachers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.AddedAt)
                .IsRequired();

            entity.HasOne(x => x.Course)
                .WithMany(c => c.CourseTeachers)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Teacher)
                .WithMany(t => t.CourseTeachers)
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.CourseId, x.TeacherId })
                .IsUnique();
        });

        modelBuilder.Entity<StudentPointTransaction>(entity =>
        {
            entity.ToTable("StudentPointTransactions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Amount)
                .IsRequired();

            entity.Property(x => x.Reason)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasOne(x => x.Student)
                .WithMany(s => s.PointTransactions)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Session)
                .WithMany()
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.HomeworkAssignment)
                .WithMany()
                .HasForeignKey(x => x.HomeworkAssignmentId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Teacher)
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => new { x.StudentId, x.SessionId, x.Reason });
            entity.HasIndex(x => new { x.StudentId, x.HomeworkAssignmentId, x.Reason });
        });

        modelBuilder.Entity<HomeworkAssignment>(entity =>
        {
            entity.ToTable("HomeworkAssignments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.TeacherText)
                .HasMaxLength(4000);

            entity.Property(x => x.StudentText)
                .HasMaxLength(4000);

            entity.Property(x => x.CodeLanguage)
                .HasMaxLength(80);

            entity.Property(x => x.StarterCode)
                .HasMaxLength(8000);

            entity.Property(x => x.MaxPoints)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(x => x.IsRequired)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(x => x.RequiresSubmission)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasOne(x => x.CourseTopic)
                .WithMany(t => t.HomeworkAssignments)
                .HasForeignKey(x => x.CourseTopicId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Session)
                .WithMany()
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => x.CourseTopicId);
        });

        modelBuilder.Entity<GroupHomeworkAssignment>(entity =>
        {
            entity.ToTable("GroupHomeworkAssignments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.UpdatedAt)
                .IsRequired();

            entity.HasOne(x => x.Group)
                .WithMany(g => g.HomeworkAssignments)
                .HasForeignKey(x => x.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.HomeworkAssignment)
                .WithMany(a => a.GroupAssignments)
                .HasForeignKey(x => x.HomeworkAssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.GroupId, x.HomeworkAssignmentId })
                .IsUnique();
        });

        modelBuilder.Entity<HomeworkSubmission>(entity =>
        {
            entity.ToTable("HomeworkSubmissions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.AnswerText)
                .HasMaxLength(8000);

            entity.Property(x => x.AnswerCode)
                .HasMaxLength(16000);

            entity.Property(x => x.AttemptNumber)
                .IsRequired()
                .HasDefaultValue(1);

            entity.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired()
                .HasDefaultValue(HomeworkSubmissionStatus.NotSubmitted);

            entity.Property(x => x.TeacherComment)
                .HasMaxLength(1000);

            entity.HasOne(x => x.HomeworkAssignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(x => x.HomeworkAssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Student)
                .WithMany(s => s.HomeworkSubmissions)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.HomeworkAssignmentId, x.StudentId, x.AttemptNumber })
                .IsUnique();
        });

        modelBuilder.Entity<HomeworkSubmissionVersion>(entity =>
        {
            entity.ToTable("HomeworkSubmissionVersions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.AnswerText)
                .HasMaxLength(8000);

            entity.Property(x => x.AnswerCode)
                .HasMaxLength(16000);

            entity.Property(x => x.VersionNumber)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasOne(x => x.HomeworkSubmission)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.HomeworkSubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.HomeworkSubmissionId, x.VersionNumber })
                .IsUnique();
        });

        modelBuilder.Entity<Achievement>(entity =>
        {
            entity.ToTable("Achievements");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.Description)
                .IsRequired()
                .HasMaxLength(700);

            entity.Property(x => x.Icon)
                .HasMaxLength(80);

            entity.Property(x => x.ConditionType)
                .HasConversion<int>()
                .IsRequired(false);

            entity.Property(x => x.RequiredValue)
                .HasDefaultValue(1);

            entity.Property(x => x.IsManual)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(x => x.CourseId);

            entity.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.Property(x => x.UpdatedAt);

            entity.HasOne(x => x.Course)
                .WithMany()
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasData(
                new Achievement
                {
                    Id = 1,
                    Title = "Первое занятие",
                    Description = "Первая отметка посещаемости в Level Up.",
                    Icon = "calendar-check",
                    IsManual = false,
                    ConditionType = AchievementConditionType.AttendanceCount,
                    RequiredValue = 1,
                    CourseId = null,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Achievement
                {
                    Id = 2,
                    Title = "100 баллов",
                    Description = "Набрано 100 XP за обучение.",
                    Icon = "star",
                    IsManual = false,
                    ConditionType = AchievementConditionType.TotalPoints,
                    RequiredValue = 100,
                    CourseId = null,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Achievement
                {
                    Id = 3,
                    Title = "5 посещений",
                    Description = "Пять посещённых занятий.",
                    Icon = "check-circle",
                    IsManual = false,
                    ConditionType = AchievementConditionType.AttendanceCount,
                    RequiredValue = 5,
                    CourseId = null,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Achievement
                {
                    Id = 4,
                    Title = "Курс завершён",
                    Description = "Ученик завершил обучение в группе.",
                    Icon = "award",
                    IsManual = false,
                    ConditionType = AchievementConditionType.CompletedCourse,
                    RequiredValue = 1,
                    CourseId = null,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        });

        modelBuilder.Entity<StudentAchievement>(entity =>
        {
            entity.ToTable("StudentAchievements");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.EarnedAt)
                .IsRequired();

            entity.Property(x => x.Comment)
                .HasMaxLength(1000);

            entity.HasOne(x => x.Student)
                .WithMany(s => s.StudentAchievements)
                .HasForeignKey(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Achievement)
                .WithMany(a => a.StudentAchievements)
                .HasForeignKey(x => x.AchievementId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Course)
                .WithMany()
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => new { x.StudentId, x.AchievementId, x.CourseId })
                .IsUnique()
                .HasFilter("\"CourseId\" IS NOT NULL");

            entity.HasIndex(x => new { x.StudentId, x.AchievementId })
                .IsUnique()
                .HasFilter("\"CourseId\" IS NULL");
        });

         modelBuilder.Entity<ChatRoom>(entity =>
        {
            entity.HasKey(e => e.Id);

            // Связь с таблицей заданий (HomeworkAssignment)
            entity.HasOne(e => e.HomeworkAssignment)
                .WithMany() // У одного задания может быть много чатов (в разных группах)
                .HasForeignKey(e => e.HomeworkAssignmentId)
                .OnDelete(DeleteBehavior.Cascade); // Удалим задание — удалится чат

            // Связь с таблицей групп (Group)
            entity.HasOne(e => e.Group)
                .WithMany() // У одной группы много чатов по разным ДЗ
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.ToTable("ChatMessages");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Text)
                .IsRequired()
                .HasMaxLength(8000);

            entity.Property(x => x.SenderType)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(x => x.SentAt)
                .IsRequired();

            entity.HasOne(x => x.ChatRoom)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.ChatRoomId);
        });
    }
}
