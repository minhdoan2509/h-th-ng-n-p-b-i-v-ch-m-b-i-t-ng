using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace GradingSystem.Shared.Messaging;

/// <summary>
/// Cấu hình kết nối RabbitMQ dùng chung.
/// </summary>
public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
}

/// <summary>
/// Helper tạo kết nối RabbitMQ với retry và khai báo topology dùng chung.
/// </summary>
public static class RabbitMqHelper
{
    public static async Task<IConnection> CreateConnectionWithRetryAsync(
        RabbitMqOptions options,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = options.Host,
            Port = options.Port,
            UserName = options.Username,
            Password = options.Password
        };

        const int maxAttempts = 15;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var connection = await factory.CreateConnectionAsync(cancellationToken);
                logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}.", options.Host, options.Port);
                return connection;
            }
            catch (Exception ex) when (attempt < maxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    ex,
                    "RabbitMQ not ready yet (attempt {Attempt}/{MaxAttempts}). Retrying in 2s...",
                    attempt,
                    maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }

        return await factory.CreateConnectionAsync(cancellationToken);
    }

    public static async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqTopology.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await DeclareAndBindQueueAsync(
            channel,
            RabbitMqTopology.SubmissionCreatedQueue,
            RabbitMqTopology.SubmissionCreatedRoutingKey,
            cancellationToken);

        await DeclareAndBindQueueAsync(
            channel,
            RabbitMqTopology.SubmissionGradedQueue,
            RabbitMqTopology.SubmissionGradedRoutingKey,
            cancellationToken);
    }

    private static async Task DeclareAndBindQueueAsync(
        IChannel channel,
        string queueName,
        string routingKey,
        CancellationToken cancellationToken)
    {
        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: queueName,
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: routingKey,
            cancellationToken: cancellationToken);
    }
}
