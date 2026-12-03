namespace GradingSystem.Shared.Models;

/// <summary>
/// Trạng thái xử lý của bài nộp trong hệ thống.
/// </summary>
public enum SubmissionStatus
{
    Submitted = 0,
    Grading = 1,
    Completed = 2,
    Failed = 3
}

/// <summary>
/// Thông tin sinh viên.
/// </summary>
public class Student
{
    public Guid Id { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}

/// <summary>
/// Thông tin bài tập và quy tắc chấm giả lập.
/// </summary>
public class Assignment
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Danh sách từ khóa mong đợi, phân tách bằng dấu phẩy, dùng cho chấm tự động giả lập.
    /// </summary>
    public string ExpectedKeywords { get; set; } = string.Empty;

    public int MinLength { get; set; } = 30;
    public int MaxScore { get; set; } = 100;
    public DateTimeOffset DueAt { get; set; }

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}

/// <summary>
/// Bài nộp của sinh viên kèm trạng thái và kết quả chấm.
/// </summary>
public class Submission
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }

    public Guid StudentId { get; set; }
    public Student? Student { get; set; }

    public string Content { get; set; } = string.Empty;
    public string Language { get; set; } = "csharp";
    public DateTimeOffset SubmittedAt { get; set; }

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;
    public double? Score { get; set; }
    public string? Feedback { get; set; }
    public DateTimeOffset? GradedAt { get; set; }
}

/// <summary>
/// Lịch sử thông báo đã gửi đến sinh viên.
/// </summary>
public class NotificationLog
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public Guid StudentId { get; set; }
    public string Message { get; set; } = string.Empty;
    public double? Score { get; set; }
    public SubmissionStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsDelivered { get; set; }
}
