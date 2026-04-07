using Shipping.Service.Domain;

namespace Shipping.Service.Messaging;

public interface IShippingEventPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
