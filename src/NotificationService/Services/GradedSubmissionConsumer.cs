using System.Text;
using System.Text.Json;
using GradingSystem.Shared.Data;
using GradingSystem.Shared.Messaging;
using GradingSystem.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using NotificationService.Hubs;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace NotificationService.Services;

/// <summary>
/// Lắng nghe sự kiện chấm hoàn thành từ RabbitMQ, lưu log thông báo vào DB
/// và đẩy thông báo realtime qua SignalR đến sinh viên tương ứng.
/// </summary>
public sealed class GradedSubmissionConsumer(
    IServiceScopeFactory scopeFactory,
    IHubContext<NotificationHub> hubContext,
    IOptions<RabbitMqOptions> rabbitOptions,
    ILogger<GradedSubmissionConsumer> logger) : BackgroundService
{
    private readonly RabbitMqOptions _rabbitOptions = rabbitOptions.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await RabbitMqHelper.CreateConnectionWithRetryAsync(
            _rabbitOptions, logger, stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await RabbitMqHelper.DeclareTopologyAsync(channel, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            await HandleMessageAsync(channel, ea, stoppingToken);
        };

        await channel.BasicConsumeAsync(
            queue: RabbitMqTopology.SubmissionGradedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "NotificationService is listening on queue '{Queue}'.",
            RabbitMqTopology.SubmissionGradedQueue);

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
            var gradedEvent = JsonSerializer.Deserialize<SubmissionGradedEvent>(json);

            if (gradedEvent is null)
            {
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                return;
            }

            using (var scope = scopeFactory.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<GradingDbContext>();
                db.NotificationLogs.Add(new NotificationLog
                {
                    Id = Guid.NewGuid(),
                    SubmissionId = gradedEvent.SubmissionId,
                    StudentId = gradedEvent.StudentId,
                    Message = $"Bài tập '{gradedEvent.AssignmentTitle}' đã chấm xong: {gradedEvent.Score} điểm.",
                    Score = gradedEvent.Score,
                    Status = gradedEvent.Status,
                    CreatedAt = DateTimeOffset.UtcNow,
                    IsDelivered = true
                });
                await db.SaveChangesAsync(stoppingToken);
            }

            var groupName = NotificationHub.GetStudentGroup(gradedEvent.StudentId.ToString());
            await hubContext.Clients.Group(groupName).SendAsync(
                "ReceiveGradingResult",
                gradedEvent,
                stoppingToken);

            logger.LogInformation(
                "Sent realtime notification for SubmissionId={SubmissionId} to StudentId={StudentId}",
                gradedEvent.SubmissionId,
                gradedEvent.StudentId);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Error processing SubmissionGradedEvent.");
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
        }
    }
}
