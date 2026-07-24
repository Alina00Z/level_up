using backend.Data;
using backend.DTOs.Gamification;
using backend.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class StudentGrowthService
{
    private readonly AppDbContext _context;

    public StudentGrowthService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StudentGrowthDashboardResponse> GetDashboardAsync(int studentId)
    {
        return new StudentGrowthDashboardResponse
        {
            GrowthCard = await BuildGrowthCardAsync(studentId),
            NextBestAction = await BuildNextBestActionAsync(studentId),
            GrowthEvents = await BuildGrowthEventsAsync(studentId)
        };
    }

    private async Task<GrowthCardDto> BuildGrowthCardAsync(int studentId)
    {
        var student = await _context.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == studentId);

        if (student == null)
            return new GrowthCardDto();

        var level = Math.Max(1, student.Level);
        var totalXp = Math.Max(0, student.TotalPoints);
        var currentLevelXp = GetRequiredXpForLevel(level);
        var nextLevelXp = GetRequiredXpForLevel(level + 1);
        var levelRange = Math.Max(1, nextLevelXp - currentLevelXp);
        var xpInsideLevel = Math.Clamp(totalXp - currentLevelXp, 0, levelRange);
        var weekStart = DateTime.UtcNow.AddDays(-7);

        var completedTopics = await _context.StudentTopicProgresses
            .CountAsync(item => item.StudentId == studentId && item.IsCompleted);
        var completedHomework = await _context.HomeworkSubmissions
            .CountAsync(item => item.StudentId == studentId && item.Status == HomeworkSubmissionStatus.Checked);
        var xpThisWeek = await _context.StudentPointTransactions
            .Where(item => item.StudentId == studentId && item.CreatedAt >= weekStart)
            .SumAsync(item => (int?)item.Amount) ?? 0;

        return new GrowthCardDto
        {
            Level = level,
            TotalXp = totalXp,
            CurrentLevelXp = currentLevelXp,
            NextLevelXp = nextLevelXp,
            XpToNextLevel = Math.Max(0, nextLevelXp - totalXp),
            ProgressPercent = Math.Clamp((int)Math.Round((double)xpInsideLevel / levelRange * 100), 0, 100),
            CompletedTopics = completedTopics,
            CompletedHomework = completedHomework,
            ActiveStreakDays = await GetActiveStreakDaysAsync(studentId),
            XpThisWeek = xpThisWeek
        };
    }

    private async Task<NextBestActionDto> BuildNextBestActionAsync(int studentId)
    {
        var urgentHomework = await FindUrgentHomeworkAsync(studentId);

        if (urgentHomework != null)
            return urgentHomework;

        var nextTopic = await FindNextTopicAsync(studentId);

        if (nextTopic != null)
            return nextTopic;

        return new NextBestActionDto
        {
            Type = "done",
            Title = "Сегодня всё завершено 🎉",
            Subtitle = "Можно повторить пройденное или заглянуть в курсы.",
            ButtonText = "К курсам",
            TargetUrl = "/student/courses"
        };
    }

    private async Task<NextBestActionDto?> FindUrgentHomeworkAsync(int studentId)
    {
        var now = DateTime.UtcNow;
        var deadlineEnd = now.AddDays(3);
        var activeGroupIds = await _context.GroupStudents
            .Where(item => item.StudentId == studentId && item.Status == GroupStudentStatus.Active)
            .Select(item => item.GroupId)
            .ToListAsync();

        if (!activeGroupIds.Any())
            return null;

        var candidates = await _context.GroupHomeworkAssignments
            .Include(item => item.Group)
                .ThenInclude(group => group!.Course)
            .Include(item => item.HomeworkAssignment)
                .ThenInclude(homework => homework!.CourseTopic)
            .Where(item =>
                activeGroupIds.Contains(item.GroupId) &&
                item.DueDate.HasValue &&
                item.DueDate.Value >= now &&
                item.DueDate.Value <= deadlineEnd)
            .OrderBy(item => item.DueDate)
            .ToListAsync();

        foreach (var candidate in candidates)
        {
            if (candidate.HomeworkAssignment == null || candidate.Group == null)
                continue;

            var hasCheckedSubmission = await _context.HomeworkSubmissions
                .AnyAsync(item =>
                    item.StudentId == studentId &&
                    item.HomeworkAssignmentId == candidate.HomeworkAssignmentId &&
                    item.Status == HomeworkSubmissionStatus.Checked);

            if (hasCheckedSubmission)
                continue;

            var courseId = candidate.HomeworkAssignment.CourseTopic?.CourseId ?? candidate.Group.CourseId;
            var topicId = candidate.HomeworkAssignment.CourseTopicId;

            return new NextBestActionDto
            {
                Type = "homework",
                Title = $"Скоро дедлайн: {candidate.HomeworkAssignment.Title}",
                Subtitle = "Лучше закрыть это задание первым.",
                CourseTitle = candidate.Group.Course?.Title,
                GroupName = candidate.Group.Name,
                CourseId = courseId,
                TopicId = topicId,
                HomeworkAssignmentId = candidate.HomeworkAssignmentId,
                DueDate = candidate.DueDate,
                RewardXp = candidate.HomeworkAssignment.MaxPoints,
                ButtonText = "Открыть ДЗ",
                TargetUrl = $"/student/courses/{courseId}?topicId={topicId}&homeworkId={candidate.HomeworkAssignmentId}#homework"
            };
        }

        return null;
    }

    private async Task<NextBestActionDto?> FindNextTopicAsync(int studentId)
    {
        var memberships = await _context.GroupStudents
            .Include(item => item.Group)
                .ThenInclude(group => group!.Course)
            .Where(item => item.StudentId == studentId && item.Status == GroupStudentStatus.Active)
            .OrderBy(item => item.JoinedAt)
            .ToListAsync();

        foreach (var membership in memberships)
        {
            if (membership.Group == null)
                continue;

            var topics = await _context.CourseTopics
                .Where(item => item.CourseId == membership.Group.CourseId)
                .OrderBy(item => item.ParentTopicId.HasValue)
                .ThenBy(item => item.OrderIndex)
                .ThenBy(item => item.Id)
                .ToListAsync();

            foreach (var topic in topics)
            {
                var progress = await _context.StudentTopicProgresses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item =>
                        item.StudentId == studentId &&
                        item.CourseTopicId == topic.Id);

                if (progress?.IsCompleted == true)
                    continue;

                return new NextBestActionDto
                {
                    Type = "topic",
                    Title = $"Продолжить обучение: {topic.Title}",
                    Subtitle = "Следующий шаг в твоём пути по курсу.",
                    CourseTitle = membership.Group.Course?.Title,
                    GroupName = membership.Group.Name,
                    CourseId = membership.Group.CourseId,
                    TopicId = topic.Id,
                    RewardXp = topic.BasePoints,
                    ButtonText = "Продолжить",
                    TargetUrl = $"/student/courses/{membership.Group.CourseId}?topicId={topic.Id}"
                };
            }
        }

        return null;
    }

    private async Task<List<GrowthEventDto>> BuildGrowthEventsAsync(int studentId)
    {
        var pointEvents = await _context.StudentPointTransactions
            .Where(item => item.StudentId == studentId)
            .OrderByDescending(item => item.CreatedAt)
            .Take(10)
            .Select(item => new GrowthEventDto
            {
                Type = "xp",
                Title = "Получен опыт",
                Description = item.Reason.ToString(),
                XpAmount = item.Amount,
                CreatedAt = item.CreatedAt,
                Icon = "zap"
            })
            .ToListAsync();

        var achievementEvents = await _context.StudentAchievements
            .Include(item => item.Achievement)
            .Where(item => item.StudentId == studentId)
            .OrderByDescending(item => item.EarnedAt)
            .Take(10)
            .Select(item => new GrowthEventDto
            {
                Type = "achievement",
                Title = "Новое достижение",
                Description = item.Achievement == null ? "Достижение" : item.Achievement.Title,
                CreatedAt = item.EarnedAt,
                Icon = item.Achievement == null || string.IsNullOrWhiteSpace(item.Achievement.Icon)
                    ? "award"
                    : item.Achievement.Icon
            })
            .ToListAsync();

        var topicEvents = await _context.StudentTopicProgresses
            .Include(item => item.CourseTopic)
            .Where(item =>
                item.StudentId == studentId &&
                item.IsCompleted &&
                item.CompletedAt.HasValue)
            .OrderByDescending(item => item.CompletedAt)
            .Take(10)
            .Select(item => new GrowthEventDto
            {
                Type = "topic",
                Title = "Тема завершена",
                Description = item.CourseTopic == null ? "Тема" : item.CourseTopic.Title,
                CreatedAt = item.CompletedAt!.Value,
                Icon = "check"
            })
            .ToListAsync();

        return pointEvents
            .Concat(achievementEvents)
            .Concat(topicEvents)
            .OrderByDescending(item => item.CreatedAt)
            .Take(10)
            .ToList();
    }

    private async Task<int> GetActiveStreakDaysAsync(int studentId)
    {
        var dates = await _context.StudentPointTransactions
            .Where(item => item.StudentId == studentId)
            .Select(item => item.CreatedAt.Date)
            .Distinct()
            .ToListAsync();

        var dateSet = dates.ToHashSet();
        var cursor = DateTime.UtcNow.Date;
        var streak = 0;

        while (dateSet.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }

    private static int GetRequiredXpForLevel(int level)
    {
        var safeLevel = Math.Max(1, level);
        return (safeLevel - 1) * (safeLevel - 1) * 100; // 1-0, 2-100, 3-400, 4-900
    }
}
