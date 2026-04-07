using Payment.Service.Domain;

namespace Payment.Service.Services;

public interface IPaymentDecisionEngine
{
    PaymentDecision Decide(PaymentRecord payment);
}
