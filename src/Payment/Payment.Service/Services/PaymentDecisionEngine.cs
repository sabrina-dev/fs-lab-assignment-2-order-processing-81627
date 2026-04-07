using Microsoft.Extensions.Options;
using Payment.Service.Domain;

namespace Payment.Service.Services;

public sealed class PaymentDecisionEngine(IOptions<PaymentSimulationOptions> options) : IPaymentDecisionEngine
{
    public PaymentDecision Decide(PaymentRecord payment)
    {
        var normalizedLast4 = NormalizeLast4(payment.CardLast4, payment.PaymentMethodToken);
        var paymentReference = $"PAY-{Random.Shared.Next(100000, 999999)}";

        if (!string.IsNullOrWhiteSpace(normalizedLast4) && options.Value.RejectedTestCards.Contains(normalizedLast4))
        {
            return new PaymentDecision
            {
                IsApproved = false,
                PaymentReference = paymentReference,
                FailureReason = $"Test card ending in {normalizedLast4} is configured for rejection."
            };
        }

        var randomValue = Random.Shared.NextDouble();
        if (randomValue <= options.Value.ApprovalRate)
        {
            return new PaymentDecision
            {
                IsApproved = true,
                PaymentReference = paymentReference
            };
        }

        return new PaymentDecision
        {
            IsApproved = false,
            PaymentReference = paymentReference,
            FailureReason = "Payment authorization was randomly rejected by the simulator."
        };
    }

    private static string? NormalizeLast4(string? cardLast4, string? paymentMethodToken)
    {
        if (!string.IsNullOrWhiteSpace(cardLast4))
        {
            return cardLast4.Trim();
        }

        if (string.IsNullOrWhiteSpace(paymentMethodToken))
        {
            return null;
        }

        var digits = new string(paymentMethodToken.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : null;
    }
}
