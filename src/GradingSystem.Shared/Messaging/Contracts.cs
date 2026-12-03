using GradingSystem.Shared.Models;

namespace GradingSystem.Shared.Messaging;

/// <summary>
/// Định nghĩa tên exchange, queue và routing key dùng chung trên RabbitMQ.
/// </summary>
public static class RabbitMqTopology
{
    public const string ExchangeName = "grading.events";
    public const string SubmissionCreatedQueue = "submission.created";
    public const string SubmissionCreatedRoutingKey = "submission.created";
    public const string SubmissionGradedQueue = "submission.graded";
    public const string SubmissionGradedRoutingKey = "submission.graded";
}

/// <summary>
/// Sự kiện phát ra khi sinh viên vừa nộp bài thành công.
/// </summary>
public record SubmissionCreatedEvent(
    Guid SubmissionId,
    Guid AssignmentId,
    Guid StudentId,
    DateTimeOffset SubmittedAt);

/// <summary>
/// Sự kiện phát ra khi Worker hoàn thành chấm tự động.
/// </summary>
public record SubmissionGradedEvent(
    Guid SubmissionId,
    Guid AssignmentId,
    string AssignmentTitle,
    Guid StudentId,
    string StudentCode,
    string StudentName,
    SubmissionStatus Status,
    double? Score,
    string? Feedback,
    DateTimeOffset SubmittedAt,
    DateTimeOffset GradedAt);
