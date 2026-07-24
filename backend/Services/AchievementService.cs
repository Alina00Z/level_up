using backend.Data;
using backend.Enums;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class AchievementService
{
    private readonly AppDbContext _context;

    public AchievementService(AppDbContext context)
    {
        _context = context;
    }

    public async Task CheckTotalPointsAchievementsAsync(int studentId)
    {
        var student = await _context.Students.FindAsync(studentId);

        if (student == null)
            return;

        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.TotalPoints);

        foreach (var achievement in achievements)
        {
            if (student.TotalPoints >= (achievement.RequiredValue ?? 1) &&
                await StudentCanReceiveCourseAchievementAsync(studentId, achievement.CourseId))
            {
                await GrantAchievementAsync(studentId, achievement, achievement.CourseId);
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckAttendanceAchievementsAsync(int studentId)
    {
        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.AttendanceCount);

        foreach (var achievement in achievements)
        {
            var attendanceCount = await CountCompletedAttendancesAsync(studentId, achievement.CourseId);

            if (attendanceCount >= (achievement.RequiredValue ?? 1))
                await GrantAchievementAsync(studentId, achievement, achievement.CourseId);
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckHomeworkAchievementsAsync(int studentId)
    {
        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.HomeworkCount);

        foreach (var achievement in achievements)
        {
            var homeworkCount = await CountCompletedHomeworksAsync(studentId, achievement.CourseId);

            if (homeworkCount >= (achievement.RequiredValue ?? 1))
                await GrantAchievementAsync(studentId, achievement, achievement.CourseId);
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckCompletedTopicsAchievementsAsync(int studentId)
    {
        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.CompletedTopicsCount);

        foreach (var achievement in achievements)
        {
            var completedTopicsCount = await CountCompletedTopicsAsync(studentId, achievement.CourseId);

            if (completedTopicsCount >= (achievement.RequiredValue ?? 1))
                await GrantAchievementAsync(studentId, achievement, achievement.CourseId);
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckCompletedCourseAchievementsAsync(int studentId)
    {
        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.CompletedCourse);

        foreach (var achievement in achievements)
        {
            if (achievement.CourseId.HasValue)
            {
                if (await HasCompletedCourseAsync(studentId, achievement.CourseId.Value))
                    await GrantAchievementAsync(studentId, achievement, achievement.CourseId);

                continue;
            }

            var completedCoursesCount = await CountCompletedCoursesAsync(studentId);

            if (completedCoursesCount >= (achievement.RequiredValue ?? 1))
                await GrantAchievementAsync(studentId, achievement, null);
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckPerfectAttendanceAchievementsAsync(int studentId)
    {
        var achievements = await GetActiveAchievementsAsync(AchievementConditionType.PerfectAttendance);

        foreach (var achievement in achievements)
        {
            if (await HasPerfectAttendanceAsync(studentId, achievement.CourseId))
                await GrantAchievementAsync(studentId, achievement, achievement.CourseId);
        }

        await _context.SaveChangesAsync();
    }

    public async Task CheckCompletedGroupAchievementsAsync(int studentId)
    {
        await CheckCompletedCourseAchievementsAsync(studentId);
    }

    public async Task<StudentAchievement?> GrantAchievementAsync(
        int studentId,
        int achievementId,
        int? courseId = null,
        string? comment = null)
    {
        var achievement = await _context.Achievements
            .FirstOrDefaultAsync(item => item.Id == achievementId && item.IsActive);

        if (achievement == null)
            return null;

        var studentAchievement = await GrantAchievementAsync(
            studentId,
            achievement,
            achievement.CourseId ?? courseId,
            comment);

        await _context.SaveChangesAsync();

        return studentAchievement;
    }

    private async Task<List<Achievement>> GetActiveAchievementsAsync(AchievementConditionType conditionType)
    {
        return await _context.Achievements
            .Where(achievement =>
                achievement.IsActive &&
                !achievement.IsManual &&
                achievement.ConditionType == conditionType)
            .ToListAsync();
    }

    private async Task<StudentAchievement?> GrantAchievementAsync(
        int studentId,
        Achievement achievement,
        int? courseId,
        string? comment = null)
    {
        var studentExists = await _context.Students.AnyAsync(student => student.Id == studentId);

        if (!studentExists)
            return null;

        if (!await StudentCanReceiveCourseAchievementAsync(studentId, courseId))
            return null;

        var alreadyGranted = await _context.StudentAchievements
            .AnyAsync(studentAchievement =>
                studentAchievement.StudentId == studentId &&
                studentAchievement.AchievementId == achievement.Id &&
                studentAchievement.CourseId == courseId);

        if (alreadyGranted)
            return null;

        var studentAchievement = new StudentAchievement
        {
            StudentId = studentId,
            AchievementId = achievement.Id,
            CourseId = courseId,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            EarnedAt = DateTime.UtcNow
        };

        _context.StudentAchievements.Add(studentAchievement);

        return studentAchievement;
    }

    private async Task<bool> StudentCanReceiveCourseAchievementAsync(int studentId, int? courseId)
    {
        if (!courseId.HasValue)
            return true;

        return await _context.GroupStudents.AnyAsync(groupStudent =>
            groupStudent.StudentId == studentId &&
            groupStudent.Group!.CourseId == courseId.Value);
    }

    private async Task<int> CountCompletedAttendancesAsync(int studentId, int? courseId)
    {
        var query = _context.Attendances
            .Where(attendance =>
                attendance.StudentId == studentId &&
                (attendance.Status == AttendanceStatus.Present ||
                 attendance.Status == AttendanceStatus.Late ||
                 attendance.Status == AttendanceStatus.Excused));

        if (courseId.HasValue)
        {
            query = query.Where(attendance =>
                attendance.Session!.Group!.CourseId == courseId.Value);
        }

        return await query.CountAsync();
    }

    private async Task<int> CountCompletedHomeworksAsync(int studentId, int? courseId)
    {
        var query = _context.HomeworkSubmissions
            .Where(submission =>
                submission.StudentId == studentId &&
                (submission.Status == HomeworkSubmissionStatus.Checked ||
                 (submission.PointsAwarded != null && submission.PointsAwarded > 0)));

        if (courseId.HasValue)
        {
            query = query.Where(submission =>
                submission.HomeworkAssignment!.CourseTopic!.CourseId == courseId.Value);
        }

        return await query
            .Select(submission => submission.HomeworkAssignmentId)
            .Distinct()
            .CountAsync();
    }

    private async Task<int> CountCompletedTopicsAsync(int studentId, int? courseId)
    {
        var query = _context.StudentTopicProgresses
            .Where(progress => progress.StudentId == studentId && progress.IsCompleted);

        if (courseId.HasValue)
        {
            query = query.Where(progress => progress.CourseTopic!.CourseId == courseId.Value);
        }

        return await query.CountAsync();
    }

    private async Task<int> CountCompletedCoursesAsync(int studentId)
    {
        var courseIds = await _context.GroupStudents
            .Where(groupStudent =>
                groupStudent.StudentId == studentId &&
                groupStudent.Status == GroupStudentStatus.Completed)
            .Select(groupStudent => groupStudent.Group!.CourseId)
            .Distinct()
            .ToListAsync();

        var completedCount = 0;

        foreach (var courseId in courseIds)
        {
            if (await HasCompletedCourseAsync(studentId, courseId))
                completedCount++;
        }

        return completedCount;
    }

    private async Task<bool> HasCompletedCourseAsync(int studentId, int courseId)
    {
        var topicIds = await _context.CourseTopics
            .Where(topic => topic.CourseId == courseId)
            .Select(topic => topic.Id)
            .ToListAsync();

        if (!topicIds.Any())
        {
            return await _context.GroupStudents.AnyAsync(groupStudent =>
                groupStudent.StudentId == studentId &&
                groupStudent.Group!.CourseId == courseId &&
                groupStudent.Status == GroupStudentStatus.Completed);
        }

        var completedTopicIds = await _context.StudentTopicProgresses
            .Where(progress =>
                progress.StudentId == studentId &&
                progress.IsCompleted &&
                topicIds.Contains(progress.CourseTopicId))
            .Select(progress => progress.CourseTopicId)
            .Distinct()
            .ToListAsync();

        return topicIds.All(topicId => completedTopicIds.Contains(topicId));
    }

    private async Task<bool> HasPerfectAttendanceAsync(int studentId, int? courseId)
    {
        var attendances = _context.Attendances
            .Where(attendance => attendance.StudentId == studentId);

        if (courseId.HasValue)
        {
            attendances = attendances.Where(attendance =>
                attendance.Session!.Group!.CourseId == courseId.Value);
        }

        var total = await attendances.CountAsync();

        if (total == 0)
            return false;

        return !await attendances.AnyAsync(attendance => attendance.Status == AttendanceStatus.Absent);
    }
}
