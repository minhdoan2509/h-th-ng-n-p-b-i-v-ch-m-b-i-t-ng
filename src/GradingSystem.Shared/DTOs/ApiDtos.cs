using GradingSystem.Shared.Models;

namespace GradingSystem.Shared.DTOs;

public record StudentDto(
    Guid Id,
    string StudentCode,
    string FullName,
    string Email);

public record AssignmentDto(
    Guid Id,
    string Code,
    string Title,
    string Description,
    string ExpectedKeywords,
    int MinLength,
    int MaxScore,
    DateTimeOffset DueAt);

public record CreateSubmissionRequest(
    Guid StudentId,
    string Content,
    string? Language = "csharp");

public record SubmissionResponseDto(
    Guid Id,
    Guid AssignmentId,
    string AssignmentCode,
    string AssignmentTitle,
    Guid StudentId,
    string StudentCode,
    string StudentName,
    string Content,
    string Language,
    DateTimeOffset SubmittedAt,
    SubmissionStatus Status,
    double? Score,
    string? Feedback,
    DateTimeOffset? GradedAt);
