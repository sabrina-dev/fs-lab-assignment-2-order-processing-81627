using Microsoft.AspNetCore.Mvc;
using SportsStore.Models;
using Stripe.Checkout;

namespace SportsStore.Controllers {

    public class OrderController : Controller {
        private IOrderRepository repository;
        private Cart cart;
        private ILogger<OrderController> logger;

        public OrderController(IOrderRepository repoService, Cart cartService, ILogger<OrderController> logService) {
            repository = repoService;
            cart = cartService;
            logger = logService;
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

                // Set up Stripe session
                var domain = $"{Request.Scheme}://{Request.Host}";
                var options = new SessionCreateOptions
                {
                    LineItems = cart.Lines.Select(line => new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(line.Product.Price * 100), // Stripe expects amounts in cents
                            Currency = "usd",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = line.Product.Name,
                            },
                        },
                        Quantity = line.Quantity,
                    }).ToList(),
                    Mode = "payment",
                    SuccessUrl = domain + $"/Order/PaymentSuccess?orderId={order.OrderID}&sessionId={{CHECKOUT_SESSION_ID}}",
                    CancelUrl = domain + $"/Order/PaymentCancel?orderId={order.OrderID}",
                };

                var service = new SessionService();
                Session session = service.Create(options);

                order.SessionId = session.Id;
                repository.SaveOrder(order); // Save Session ID

                logger.LogInformation("Redirecting to Stripe Checkout for OrderId: {OrderId}", order.OrderID);
                Response.Headers.Add("Location", session.Url);
                return new StatusCodeResult(303);
            } else {
                logger.LogWarning("Checkout failed due to model validation errors");
                return View();
            }
        }

        public IActionResult PaymentSuccess(int orderId, string sessionId) {
            var order = repository.Orders.FirstOrDefault(o => o.OrderID == orderId);
            if (order != null && order.SessionId == sessionId) {
                var service = new SessionService();
                Session session = service.Get(sessionId);

                if (session.PaymentStatus == "paid") {
                    order.PaymentIntentId = session.PaymentIntentId;
                    repository.SaveOrder(order);
                    logger.LogInformation("Payment successful for OrderId: {OrderId}", order.OrderID);
                    cart.Clear();
                    return RedirectToPage("/Completed", new { orderId = order.OrderID });
                }
            }
            logger.LogWarning("Payment verification failed for OrderId: {OrderId}", orderId);
            return RedirectToAction("Checkout");
        }

        public IActionResult PaymentCancel(int orderId) {
            logger.LogInformation("Payment cancelled for OrderId: {OrderId}", orderId);
            return RedirectToAction("Checkout");
        }
    }
}
