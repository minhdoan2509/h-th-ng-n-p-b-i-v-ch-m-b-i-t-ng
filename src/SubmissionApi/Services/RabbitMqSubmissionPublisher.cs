using System.Text;
using System.Text.Json;
using GradingSystem.Shared.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace SubmissionApi.Services;

/// <summary>
/// Service gửi sự kiện nộp bài lên RabbitMQ.
/// </summary>
public interface ISubmissionEventPublisher
{
    Task PublishSubmissionCreatedAsync(SubmissionCreatedEvent @event, CancellationToken cancellationToken = default);
}

public sealed class RabbitMqSubmissionPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqSubmissionPublisher> logger) : ISubmissionEventPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options = options.Value;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishSubmissionCreatedAsync(
        SubmissionCreatedEvent @event,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var channel = await EnsureChannelAsync(cancellationToken);
            var payload = JsonSerializer.Serialize(@event);
            var body = Encoding.UTF8.GetBytes(payload);

            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = @event.SubmissionId.ToString()
            };

            await channel.BasicPublishAsync(
                exchange: RabbitMqTopology.ExchangeName,
                routingKey: RabbitMqTopology.SubmissionCreatedRoutingKey,
                mandatory: false,
                basicProperties: props,
                body: body,
                cancellationToken: cancellationToken);

            logger.LogInformation(
                "Published SubmissionCreatedEvent for SubmissionId={SubmissionId}",
                @event.SubmissionId);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<IChannel> EnsureChannelAsync(CancellationToken cancellationToken)
    {
        if (_connection is not { IsOpen: true })
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _connection = await RabbitMqHelper.CreateConnectionWithRetryAsync(_options, logger, cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
            await RabbitMqHelper.DeclareTopologyAsync(_channel, cancellationToken);
        }
        else if (_channel is not { IsOpen: true })
        {
            _channel?.Dispose();
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
            await RabbitMqHelper.DeclareTopologyAsync(_channel, cancellationToken);
        }

        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _lock.Dispose();
    }
}
