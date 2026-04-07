using Microsoft.Extensions.Logging;
using SportsStore.Models;
using Stripe;
using Stripe.Checkout;

namespace SportsStore.Services {

    public class StripePaymentService : IStripePaymentService {

        private readonly ILogger<StripePaymentService> logger;

        public StripePaymentService(ILogger<StripePaymentService> logger) {
            this.logger = logger;
        }

        public Session CreateCheckoutSession(Order order, IEnumerable<CartLine> cartLines, string domain) {

            var options = new SessionCreateOptions {
                LineItems = cartLines.Select(line => new SessionLineItemOptions {
                    PriceData = new SessionLineItemPriceDataOptions {
                        UnitAmount = (long)(line.Product.Price * 100),
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions {
                            Name = line.Product.Name,
                        },
                    },
                    Quantity = line.Quantity,
                }).ToList(),
                Mode = "payment",
                SuccessUrl = domain + $"/Order/PaymentSuccess?orderId={order.OrderID}&sessionId={{CHECKOUT_SESSION_ID}}",
                CancelUrl = domain + $"/Order/PaymentCancel?orderId={order.OrderID}",
                PaymentIntentData = new SessionPaymentIntentDataOptions {
                    Metadata = new Dictionary<string, string> {
                        { "orderId", order.OrderID.ToString() },
                        { "tracking", order.PaymentTrackingToken }
                    }
                },
                Metadata = new Dictionary<string, string> {
                    { "orderId", order.OrderID.ToString() },
                    { "tracking", order.PaymentTrackingToken }
                }
            };

            try {
                var service = new SessionService();
                Session session = service.Create(options);

                logger.LogInformation(
                    "Stripe checkout session created for OrderId {OrderId} with SessionId {SessionId}",
                    order.OrderID, session.Id);

                return session;
            } catch (StripeException ex) {
                logger.LogError(ex,
                    "Stripe error while creating checkout session for OrderId {OrderId}",
                    order.OrderID);
                throw;
            } catch (Exception ex) {
                logger.LogError(ex,
                    "Unexpected error while creating checkout session for OrderId {OrderId}",
                    order.OrderID);
                throw;
            }
        }

        public Session GetSession(string sessionId) {
            try {
                var service = new SessionService();
                Session session = service.Get(sessionId);

                logger.LogInformation(
                    "Retrieved Stripe session {SessionId} with status {PaymentStatus}",
                    sessionId, session.PaymentStatus);

                return session;
            } catch (StripeException ex) {
                logger.LogError(ex,
                    "Stripe error while retrieving session {SessionId}",
                    sessionId);
                throw;
            } catch (Exception ex) {
                logger.LogError(ex,
                    "Unexpected error while retrieving session {SessionId}",
                    sessionId);
                throw;
            }
        }
    }
}
