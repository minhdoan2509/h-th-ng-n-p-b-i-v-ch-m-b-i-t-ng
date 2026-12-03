using GradingSystem.Shared.Data;
using GradingSystem.Shared.DTOs;
using GradingSystem.Shared.Messaging;
using GradingSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;
using SubmissionApi.Services;

namespace SubmissionApi.Endpoints;

public static class GradingEndpoints
{
    public static void MapGradingEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "SubmissionApi" }));

        app.MapGet("/config", (IConfiguration config) => Results.Ok(new
        {
            notificationHubUrl = config["PublicNotificationHubUrl"] ?? "http://localhost:5002/hubs/notifications"
        }));

        app.MapGet("/students", async (GradingDbContext db, CancellationToken ct) =>
        {
            var students = await db.Students
                .AsNoTracking()
                .OrderBy(s => s.StudentCode)
                .Select(s => new StudentDto(s.Id, s.StudentCode, s.FullName, s.Email))
                .ToListAsync(ct);

            return Results.Ok(students);
        });

        // 1. Tra cứu danh sách bài tập
        app.MapGet("/assignments", async (GradingDbContext db, CancellationToken ct) =>
        {
            var assignments = await db.Assignments
                .AsNoTracking()
                .OrderBy(a => a.Code)
                .Select(a => new AssignmentDto(
                    a.Id,
                    a.Code,
                    a.Title,
                    a.Description,
                    a.ExpectedKeywords,
                    a.MinLength,
                    a.MaxScore,
                    a.DueAt))
                .ToListAsync(ct);

            return Results.Ok(assignments);
        });

        // 2. Nộp bài cho một bài tập -> 3. Tạo submission với trạng thái Submitted -> 4. Đưa yêu cầu chấm vào RabbitMQ
        app.MapPost("/assignments/{id:guid}/submissions", async (
            Guid id,
            CreateSubmissionRequest request,
            GradingDbContext db,
            ISubmissionEventPublisher publisher,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Content))
            {
                return Results.BadRequest(new { error = "Nội dung bài nộp không được để trống." });
            }

            var assignment = await db.Assignments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
            if (assignment is null)
            {
                return Results.NotFound(new { error = $"Không tìm thấy bài tập với id {id}." });
            }

            var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == request.StudentId, ct);
            if (student is null)
            {
                return Results.NotFound(new { error = $"Không tìm thấy sinh viên với id {request.StudentId}." });
            }

            var submission = new Submission
            {
                Id = Guid.NewGuid(),
                AssignmentId = assignment.Id,
                StudentId = student.Id,
                Content = request.Content.Trim(),
                Language = string.IsNullOrWhiteSpace(request.Language) ? "csharp" : request.Language.Trim(),
                SubmittedAt = DateTimeOffset.UtcNow,
                Status = SubmissionStatus.Submitted
            };

            db.Submissions.Add(submission);
            await db.SaveChangesAsync(ct);

            await publisher.PublishSubmissionCreatedAsync(
                new SubmissionCreatedEvent(
                    submission.Id,
                    submission.AssignmentId,
                    submission.StudentId,
                    submission.SubmittedAt),
                ct);

            var response = MapToDto(submission, assignment, student);
            return Results.Created($"/submissions/{submission.Id}", response);
        });

        // Tra cứu chi tiết một bài nộp
        app.MapGet("/submissions/{id:guid}", async (Guid id, GradingDbContext db, CancellationToken ct) =>
        {
            var submission = await db.Submissions
                .AsNoTracking()
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s => s.Id == id, ct);

            if (submission is null)
            {
                return Results.NotFound(new { error = $"Không tìm thấy bài nộp với id {id}." });
            }

            return Results.Ok(MapToDto(submission, submission.Assignment!, submission.Student!));
        });

        // Tra cứu danh sách bài nộp của một sinh viên
        app.MapGet("/students/{studentId:guid}/submissions", async (Guid studentId, GradingDbContext db, CancellationToken ct) =>
        {
            var studentExists = await db.Students.AsNoTracking().AnyAsync(s => s.Id == studentId, ct);
            if (!studentExists)
            {
                return Results.NotFound(new { error = $"Không tìm thấy sinh viên với id {studentId}." });
            }

            var submissions = await db.Submissions
                .AsNoTracking()
                .Where(s => s.StudentId == studentId)
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync(ct);

            var result = submissions.Select(s => MapToDto(s, s.Assignment!, s.Student!)).ToList();
            return Results.Ok(result);
        });
    }

    private static SubmissionResponseDto MapToDto(Submission s, Assignment a, Student st) =>
        new(
            s.Id,
            s.AssignmentId,
            a.Code,
            a.Title,
            s.StudentId,
            st.StudentCode,
            st.FullName,
            s.Content,
            s.Language,
            s.SubmittedAt,
            s.Status,
            s.Score,
            s.Feedback,
            s.GradedAt);
}
