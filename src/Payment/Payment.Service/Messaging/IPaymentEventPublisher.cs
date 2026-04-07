using Payment.Service.Domain;

namespace Payment.Service.Messaging;

public interface IPaymentEventPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
