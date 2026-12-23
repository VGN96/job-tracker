namespace JobTracker.Application.Abstractions;

/// <summary>Port for publishing integration events. RabbitMQ implements this in Infrastructure.</summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class;
}

/// <summary>Raised when a follow-up date is set. Consumed by the Reminders service.</summary>
public sealed record FollowUpScheduled(Guid ApplicationId, string Company, string Role, DateOnly FollowUpOn);
