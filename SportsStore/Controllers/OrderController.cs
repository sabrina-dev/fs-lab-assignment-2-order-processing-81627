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
            logger.LogInformation("Checkout flow started");
            return View(new Order());
        }

        [HttpPost]
        public IActionResult Checkout(Order order) {
            if (cart.Lines.Count() == 0) {
                ModelState.AddModelError("", "Sorry, your cart is empty!");
            }
            if (ModelState.IsValid) {
                order.Lines = cart.Lines.ToArray();
                repository.SaveOrder(order);

                var orderTotal = cart.ComputeTotalValue();
                logger.LogInformation("Order created with ID {OrderId} and total {OrderTotal}",
                    order.OrderID, orderTotal);

                try {
                    var domain = $"{Request.Scheme}://{Request.Host}";
                    Session session = stripePaymentService.CreateCheckoutSession(order, cart.Lines, domain);

                    order.SessionId = session.Id;
                    repository.SaveOrder(order); // Save Session ID

                    logger.LogInformation(
                        "Redirecting to Stripe Checkout for OrderId {OrderId} with SessionId {SessionId}",
                        order.OrderID, order.SessionId);

                    Response.Headers.Location = session.Url;
                    return new StatusCodeResult(303);
                } catch (Exception ex) {
                    logger.LogError(ex,
                        "Error during checkout for OrderId {OrderId}",
                        order.OrderID);

                    ModelState.AddModelError("",
                        "There was a problem initiating payment. Please try again.");
                    return View(order);
                }
            } else {
                logger.LogWarning("Checkout failed due to model validation errors");
                return View();
            }
        }

        public IActionResult PaymentSuccess(int orderId, string sessionId) {
            try {
                var order = repository.Orders.FirstOrDefault(o => o.OrderID == orderId);
                if (order != null && order.SessionId == sessionId) {
                    Session session = stripePaymentService.GetSession(sessionId);

                    if (session.PaymentStatus == "paid") {
                        order.PaymentIntentId = session.PaymentIntentId;
                        repository.SaveOrder(order);

                        logger.LogInformation(
                            "Payment successful for OrderId {OrderId} with PaymentIntentId {PaymentIntentId} and SessionId {SessionId}",
                            order.OrderID, order.PaymentIntentId, sessionId);

                        cart.Clear();
                        return RedirectToPage("/Completed", new { orderId = order.OrderID });
                    }

                    logger.LogWarning(
                        "Payment status not paid for OrderId {OrderId} and SessionId {SessionId}. Status was {Status}.",
                        orderId, sessionId, session.PaymentStatus);
                } else {
                    logger.LogWarning(
                        "Payment verification failed for OrderId {OrderId} and SessionId {SessionId}: order not found or SessionId mismatch.",
                        orderId, sessionId);
                }
            } catch (Exception ex) {
                logger.LogError(ex,
                    "Error verifying payment for OrderId {OrderId} and SessionId {SessionId}",
                    orderId, sessionId);
            }

            return RedirectToAction("Checkout");
        }

        public IActionResult PaymentCancel(int orderId) {
            logger.LogInformation("Payment cancelled for OrderId: {OrderId}", orderId);
            return RedirectToAction("Checkout");
        }
    }
}
