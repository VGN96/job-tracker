using System.Text.Json;
using JobTracker.Application.Abstractions;
using RabbitMQ.Client;

namespace JobTracker.Infrastructure.Messaging;

/// <summary>
/// Publishes integration events to a durable topic exchange over RabbitMQ.
/// The routing key is chosen from the event type, so new events need only a new mapping.
/// Azure Service Bus can later replace this class behind the same IEventPublisher interface.
/// </summary>
public sealed class RabbitMqEventPublisher(RabbitMqOptions options) : IEventPublisher, IAsyncDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class
    {
        var channel = await GetChannelAsync(ct);
        var routingKey = RoutingKeyFor<TEvent>();
        var body = JsonSerializer.SerializeToUtf8Bytes(@event);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Type = typeof(TEvent).Name
        };

        await channel.BasicPublishAsync(
            exchange: options.Exchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: ct);
    }

    private string RoutingKeyFor<TEvent>() => typeof(TEvent).Name switch
    {
        "FollowUpScheduled" => options.FollowUpRoutingKey,
        _ => throw new InvalidOperationException($"No routing key mapped for {typeof(TEvent).Name}.")
    };

    private async Task<IChannel> GetChannelAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_channel is { IsOpen: true }) return _channel;

            var factory = new ConnectionFactory
            {
                HostName = options.HostName,
                Port = options.Port,
                UserName = options.UserName,
                Password = options.Password
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _channel = await _connection.CreateChannelAsync(cancellationToken: ct);

            await _channel.ExchangeDeclareAsync(
                exchange: options.Exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: ct);

            await _channel.QueueDeclareAsync(
                queue: options.RemindersQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: ct);

            await _channel.QueueBindAsync(
                queue: options.RemindersQueue,
                exchange: options.Exchange,
                routingKey: options.FollowUpRoutingKey,
                cancellationToken: ct);

            return _channel;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        _gate.Dispose();
    }
}
