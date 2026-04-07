using Microsoft.AspNetCore.Mvc;
using SportsStore.Models;
using SportsStore.Services;
using Stripe.Checkout;

namespace SportsStore.Controllers {

    public class OrderController : Controller {
        private readonly IOrderRepository repository;
        private readonly Cart cart;
        private readonly ILogger<OrderController> logger;
        private readonly IStripePaymentService stripePaymentService;

        public OrderController(
            IOrderRepository repoService,
            Cart cartService,
            ILogger<OrderController> logService,
            IStripePaymentService stripePaymentService) {
            repository = repoService;
            cart = cartService;
            logger = logService;
            this.stripePaymentService = stripePaymentService;
        }

        public ViewResult Checkout() {
            logger.LogInformation("Checkout flow started for CorrelationId {CorrelationId}",
                HttpContext.TraceIdentifier);
            return View(new Order());
        }

        [HttpPost]
        public IActionResult Checkout(Order order) {
            if (!cart.Lines.Any()) {
                ModelState.AddModelError("", "Sorry, your cart is empty!");
            }
            if (!ModelState.IsValid) {
                logger.LogWarning("Checkout failed due to model validation errors for CorrelationId {CorrelationId}", HttpContext?.TraceIdentifier ?? "n/a");
                return View(order);
            }

            order.Lines = cart.Lines.ToArray();
            order.PaymentStatus = "pending";

            repository.SaveOrder(order);
            logger.LogInformation("Order persisted with pending payment. OrderId {OrderId}, Total {Total}, CorrelationId {CorrelationId}",
                order.OrderID, cart.ComputeTotalValue(), HttpContext.TraceIdentifier);

            try {
                var domain = $"{Request.Scheme}://{Request.Host}";
                Session session = stripePaymentService.CreateCheckoutSession(order, cart.Lines, domain);

                order.SessionId = session.Id;
                order.PaymentIntentId = session.PaymentIntentId;
                order.PaymentAmount = session.AmountTotal.HasValue ? session.AmountTotal.Value / 100m : null;
                order.PaymentCurrency = session.Currency;
                order.PaymentCreatedAt = session.Created == default
                    ? null
                    : new DateTimeOffset(DateTime.SpecifyKind(session.Created, DateTimeKind.Utc));

                repository.SaveOrder(order); // Save Session info / amounts

                logger.LogInformation(
                    "Redirecting to Stripe Checkout for OrderId {OrderId} with SessionId {SessionId} and CorrelationId {CorrelationId}",
                    order.OrderID, order.SessionId, HttpContext.TraceIdentifier);

                Response.Headers.Location = session.Url;
                return new StatusCodeResult(303);
            } catch (Exception ex) {
                order.PaymentStatus = "failed";
                repository.SaveOrder(order);

                logger.LogError(ex,
                    "Error during checkout for OrderId {OrderId} CorrelationId {CorrelationId}",
                    order.OrderID, HttpContext.TraceIdentifier);

                ModelState.AddModelError("",
                    "There was a problem initiating payment. Please try again.");
                return View(order);
            }
        }

        public IActionResult PaymentSuccess(int orderId, string sessionId) {
            var order = repository.Orders.FirstOrDefault(o => o.OrderID == orderId);
            if (order == null || order.SessionId != sessionId) {
                logger.LogWarning(
                    "Payment verification failed for OrderId {OrderId} and SessionId {SessionId}: order not found or SessionId mismatch. CorrelationId {CorrelationId}",
                    orderId, sessionId, HttpContext.TraceIdentifier);
                TempData["PaymentMessage"] = "We could not verify your payment. Please contact support or try again.";
                return RedirectToAction("Checkout");
            }

            try {
                Session session = stripePaymentService.GetSession(sessionId);

                order.PaymentIntentId = session.PaymentIntentId;
                order.PaymentAmount = session.AmountTotal.HasValue ? session.AmountTotal.Value / 100m : order.PaymentAmount;
                order.PaymentCurrency = session.Currency ?? order.PaymentCurrency;
                order.PaymentCreatedAt = session.Created == default
                    ? order.PaymentCreatedAt
                    : new DateTimeOffset(DateTime.SpecifyKind(session.Created, DateTimeKind.Utc));

                if (session.PaymentStatus == "paid") {
                    order.PaymentStatus = "paid";
                    repository.SaveOrder(order);

                    logger.LogInformation(
                        "Payment successful for OrderId {OrderId} with PaymentIntentId {PaymentIntentId} and SessionId {SessionId}. CorrelationId {CorrelationId}",
                        order.OrderID, order.PaymentIntentId, sessionId, HttpContext.TraceIdentifier);
                    cart.Clear();
                    return RedirectToPage("/Completed", new { orderId = order.OrderID });
                }

                order.PaymentStatus = session.PaymentStatus ?? "payment_failed";
                repository.SaveOrder(order);

                logger.LogWarning(
                    "Payment status not paid for OrderId {OrderId} and SessionId {SessionId}. Status was {Status}. CorrelationId {CorrelationId}",
                    orderId, sessionId, session.PaymentStatus, HttpContext.TraceIdentifier);

                TempData["PaymentMessage"] = "Payment was not completed. You were not charged.";
            } catch (Exception ex) {
                logger.LogError(ex,
                    "Error verifying payment for OrderId {OrderId} and SessionId {SessionId}. CorrelationId {CorrelationId}",
                    orderId, sessionId, HttpContext.TraceIdentifier);
                TempData["PaymentMessage"] = "We could not verify your payment. Please try again.";
            }

            return RedirectToAction("Checkout");
        }

        public IActionResult PaymentCancel(int orderId) {
            var order = repository.Orders.FirstOrDefault(o => o.OrderID == orderId);
            if (order != null) {
                order.PaymentStatus = "canceled";
                repository.SaveOrder(order);
            }

            logger.LogInformation("Payment cancelled for OrderId: {OrderId} CorrelationId {CorrelationId}", orderId, HttpContext.TraceIdentifier);
            TempData["PaymentMessage"] = "Payment was cancelled. Your order has not been placed.";
            return RedirectToAction("Checkout");
        }
    }
}
