using System.Text;
using System.Text.Json;
using GradingSystem.Shared.Data;
using GradingSystem.Shared.Grading;
using GradingSystem.Shared.Messaging;
using GradingSystem.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace GradingWorker;

/// <summary>
/// Worker lắng nghe sự kiện nộp bài từ RabbitMQ, chấm tự động giả lập,
/// lưu kết quả vào DB và phát sự kiện chấm xong lên RabbitMQ.
/// </summary>
public sealed class GradingBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<RabbitMqOptions> rabbitOptions,
    ILogger<GradingBackgroundService> logger) : BackgroundService
{
    private readonly RabbitMqOptions _rabbitOptions = rabbitOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await RabbitMqHelper.CreateConnectionWithRetryAsync(
            _rabbitOptions, logger, stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await RabbitMqHelper.DeclareTopologyAsync(channel, stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            await HandleMessageAsync(channel, ea, stoppingToken);
        };

        await channel.BasicConsumeAsync(
            queue: RabbitMqTopology.SubmissionCreatedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("GradingWorker is listening on queue '{Queue}'.", RabbitMqTopology.SubmissionCreatedQueue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(
        IChannel channel,
        BasicDeliverEventArgs ea,
        CancellationToken stoppingToken)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            var createdEvent = JsonSerializer.Deserialize<SubmissionCreatedEvent>(json);

            if (createdEvent is null)
            {
                logger.LogWarning("Received invalid SubmissionCreatedEvent payload.");
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                return;
            }

            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<GradingDbContext>();

            var submission = await db.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s => s.Id == createdEvent.SubmissionId, stoppingToken);

            if (submission is null || submission.Assignment is null || submission.Student is null)
            {
                logger.LogWarning("Submission {SubmissionId} not found in database.", createdEvent.SubmissionId);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                return;
            }

            submission.Status = SubmissionStatus.Grading;
            await db.SaveChangesAsync(stoppingToken);

            // Mô phỏng thời gian Worker xử lý chấm bài tự động
            await Task.Delay(TimeSpan.FromSeconds(1.5), stoppingToken);

            var result = SimulatedGrader.Grade(submission.Assignment, submission.Content);
            submission.Score = result.Score;
            submission.Feedback = result.Feedback;
            submission.Status = result.Status;
            submission.GradedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(stoppingToken);

            var gradedEvent = new SubmissionGradedEvent(
                submission.Id,
                submission.AssignmentId,
                submission.Assignment.Title,
                submission.StudentId,
                submission.Student.StudentCode,
                submission.Student.FullName,
                submission.Status,
                submission.Score,
                submission.Feedback,
                submission.SubmittedAt,
                submission.GradedAt.Value);

            var outBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(gradedEvent));
            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = submission.Id.ToString()
            };

            await channel.BasicPublishAsync(
                exchange: RabbitMqTopology.ExchangeName,
                routingKey: RabbitMqTopology.SubmissionGradedRoutingKey,
                mandatory: false,
                basicProperties: props,
                body: outBody,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "Graded SubmissionId={SubmissionId}, Score={Score}, Status={Status}",
                submission.Id,
                submission.Score,
                submission.Status);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Error processing SubmissionCreatedEvent.");
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
        }
    }
}
