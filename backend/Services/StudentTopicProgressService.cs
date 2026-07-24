using backend.Data;
using backend.Enums;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class StudentTopicProgressService
{
    private readonly AppDbContext _context;

    public StudentTopicProgressService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StudentTopicProgress?> RecalculateBySessionAsync(int sessionId, int studentId)
    {
        var session = await _context.Sessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId);

        if (session == null)
            return null;

        return await RecalculateTopicProgressAsync(studentId, session.CourseTopicId);
    }

    public async Task<StudentTopicProgress?> RecalculateByHomeworkAssignmentAsync(int homeworkAssignmentId, int studentId)
    {
        var assignment = await _context.HomeworkAssignments
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == homeworkAssignmentId);

        if (assignment == null)
            return null;

        return await RecalculateTopicProgressAsync(studentId, assignment.CourseTopicId);
    }

    public async Task RecalculateCourseProgressAsync(int studentId, int courseId)
    {
        var topicIds = await _context.CourseTopics
            .Where(topic => topic.CourseId == courseId)
            .Select(topic => topic.Id)
            .ToListAsync();

        foreach (var topicId in topicIds)
        {
            await RecalculateTopicProgressAsync(studentId, topicId);
        }
    }

    public async Task<StudentTopicProgress?> SetManualCompletionAsync(
        int studentId,
        int courseTopicId,
        bool isCompleted,
        string? comment)
    {
        var progress = await GetOrCreateProgressAsync(studentId, courseTopicId);

        if (progress == null)
            return null;

        progress.IsManuallyCompleted = isCompleted;
        progress.ManualComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

        return await RecalculateTopicProgressAsync(studentId, courseTopicId);
    }

    public async Task<StudentTopicProgress?> RecalculateTopicProgressAsync(int studentId, int courseTopicId)
    {
        var topic = await _context.CourseTopics
            .FirstOrDefaultAsync(item => item.Id == courseTopicId);

        if (topic == null)
            return null;

        var progress = await GetOrCreateProgressAsync(studentId, courseTopicId);

        if (progress == null)
            return null;

        progress.AttendanceCompleted = await HasCompletedAttendanceAsync(studentId, courseTopicId);
        progress.HomeworkCompleted = await HasCompletedHomeworkAsync(studentId, courseTopicId);

        var wasCompleted = progress.IsCompleted;
        progress.IsCompleted = topic.CompletionRule switch
        {
            TopicCompletionRule.Manual => progress.IsManuallyCompleted,
            TopicCompletionRule.Attendance => progress.AttendanceCompleted || progress.IsManuallyCompleted,
            TopicCompletionRule.Homework => progress.HomeworkCompleted || progress.IsManuallyCompleted,
            TopicCompletionRule.HomeworkAndAttendance =>
                (progress.AttendanceCompleted && progress.HomeworkCompleted) || progress.IsManuallyCompleted,
            _ => progress.IsManuallyCompleted
        };

        if (progress.IsCompleted && !wasCompleted)
        {
            progress.CompletedAt = DateTime.UtcNow;
        }
        else if (!progress.IsCompleted)
        {
            progress.CompletedAt = null;
        }

        progress.MasteryLevel = await CalculateMasteryLevelAsync(progress, studentId, courseTopicId);
        progress.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return progress;
    }

    private async Task<StudentTopicProgress?> GetOrCreateProgressAsync(int studentId, int courseTopicId)
    {
        var studentExists = await _context.Students.AnyAsync(item => item.Id == studentId);
        var topicExists = await _context.CourseTopics.AnyAsync(item => item.Id == courseTopicId);

        if (!studentExists || !topicExists)
            return null;

        var progress = await _context.StudentTopicProgresses
            .FirstOrDefaultAsync(item =>
                item.StudentId == studentId &&
                item.CourseTopicId == courseTopicId);

        if (progress != null)
            return progress;

        progress = new StudentTopicProgress
        {
            StudentId = studentId,
            CourseTopicId = courseTopicId,
            UpdatedAt = DateTime.UtcNow
        };

        _context.StudentTopicProgresses.Add(progress);

        return progress;
    }

    private async Task<bool> HasCompletedAttendanceAsync(int studentId, int courseTopicId)
    {
        return await _context.Attendances
            .AnyAsync(attendance =>
                attendance.StudentId == studentId &&
                attendance.Session!.CourseTopicId == courseTopicId &&
                (attendance.Status == AttendanceStatus.Present ||
                 attendance.Status == AttendanceStatus.Late ||
                 attendance.Status == AttendanceStatus.Excused));
    }

    private async Task<bool> HasCompletedHomeworkAsync(int studentId, int courseTopicId)
    {
        var requiredHomeworkIds = await GetAssignedRequiredHomeworkIdsAsync(studentId, courseTopicId);

        if (!requiredHomeworkIds.Any())
            return true;

        var checkedHomeworkIds = await _context.HomeworkSubmissions
            .Where(submission =>
                submission.StudentId == studentId &&
                requiredHomeworkIds.Contains(submission.HomeworkAssignmentId) &&
                submission.Status == HomeworkSubmissionStatus.Checked)
            .Select(submission => submission.HomeworkAssignmentId)
            .Distinct()
            .ToListAsync();

        return requiredHomeworkIds.All(homeworkId => checkedHomeworkIds.Contains(homeworkId));
    }

    private async Task<List<int>> GetAssignedRequiredHomeworkIdsAsync(int studentId, int courseTopicId)
    {
        var groupIds = await _context.GroupStudents
            .Where(item =>
                item.StudentId == studentId &&
                item.Status == GroupStudentStatus.Active &&
                item.Group!.Course!.Topics.Any(topic => topic.Id == courseTopicId))
            .Select(item => item.GroupId)
            .ToListAsync();

        if (!groupIds.Any())
            return [];

        return await _context.GroupHomeworkAssignments
            .Where(item =>
                groupIds.Contains(item.GroupId) &&
                item.HomeworkAssignment != null &&
                item.HomeworkAssignment.IsRequired &&
                item.HomeworkAssignment.CourseTopicId == courseTopicId)
            .Select(item => item.HomeworkAssignmentId)
            .Distinct()
            .ToListAsync();
    }

    private async Task<List<AssignedHomeworkTarget>> GetAssignedRequiredHomeworksAsync(int studentId, int courseTopicId)
    {
        var homeworkIds = await GetAssignedRequiredHomeworkIdsAsync(studentId, courseTopicId);

        if (!homeworkIds.Any())
            return [];

        return await _context.HomeworkAssignments
            .Where(item => homeworkIds.Contains(item.Id))
            .Select(item => new AssignedHomeworkTarget(item.Id, item.MaxPoints))
            .Distinct()
            .ToListAsync();
    }

    private async Task<StudentTopicMasteryLevel> CalculateMasteryLevelAsync(
        StudentTopicProgress progress,
        int studentId,
        int courseTopicId)
    {
        if (progress.IsCompleted)
        {
            return await HasConfidentHomeworkResultAsync(studentId, courseTopicId)
                ? StudentTopicMasteryLevel.Confident
                : StudentTopicMasteryLevel.Completed;
        }

        if (await HasTopicInteractionAsync(studentId, courseTopicId))
            return StudentTopicMasteryLevel.InProgress;

        return StudentTopicMasteryLevel.NotStarted;
    }

    private async Task<bool> HasTopicInteractionAsync(int studentId, int courseTopicId)
    {
        var hasNote = await _context.StudentTopicNotes
            .AnyAsync(note =>
                note.StudentId == studentId &&
                note.CourseTopicId == courseTopicId &&
                (!string.IsNullOrWhiteSpace(note.Content) ||
                 !string.IsNullOrWhiteSpace(note.Notes) ||
                 !string.IsNullOrWhiteSpace(note.UnderstoodText) ||
                 !string.IsNullOrWhiteSpace(note.DifficultText)));

        if (hasNote)
            return true;

        var hasHomeworkSubmission = await _context.HomeworkSubmissions
            .AnyAsync(submission =>
                submission.StudentId == studentId &&
                submission.HomeworkAssignment!.CourseTopicId == courseTopicId);

        if (hasHomeworkSubmission)
            return true;

        return await _context.Attendances
            .AnyAsync(attendance =>
                attendance.StudentId == studentId &&
                attendance.Session!.CourseTopicId == courseTopicId);
    }

    private async Task<bool> HasConfidentHomeworkResultAsync(int studentId, int courseTopicId)
    {
        var requiredHomeworks = await GetAssignedRequiredHomeworksAsync(studentId, courseTopicId);

        if (!requiredHomeworks.Any())
            return false;

        foreach (var homework in requiredHomeworks)
        {
            var bestPoints = await _context.HomeworkSubmissions
                .Where(submission =>
                    submission.StudentId == studentId &&
                    submission.HomeworkAssignmentId == homework.Id &&
                    submission.Status == HomeworkSubmissionStatus.Checked &&
                    submission.PointsAwarded.HasValue)
                .MaxAsync(submission => (int?)submission.PointsAwarded);

            var maxPoints = Math.Max(1, homework.MaxPoints);
            if (!bestPoints.HasValue || bestPoints.Value < maxPoints * 0.8)
                return false;
        }

        return true;
    }

    private record AssignedHomeworkTarget(int Id, int MaxPoints);
}
