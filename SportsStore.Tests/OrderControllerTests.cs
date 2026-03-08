using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using SportsStore.Controllers;
using SportsStore.Models;
using SportsStore.Services;
using Xunit;

namespace SportsStore.Tests {

    public class OrderControllerTests {

        [Fact]
        public void Cannot_Checkout_Empty_Cart() {
            // Arrange - create a mock repository
            Mock<IOrderRepository> mock = new Mock<IOrderRepository>();
            // Arrange - create an empty cart
            Cart cart = new Cart();
            // Arrange - create the order
            Order order = new Order();
            // Arrange - create a mock logger and Stripe service
            var mockLogger = new Mock<ILogger<OrderController>>();
            var mockStripeService = new Mock<IStripePaymentService>();
            // Arrange - create an instance of the controller
            OrderController target = new OrderController(
                mock.Object,
                cart,
                mockLogger.Object,
                mockStripeService.Object);

            // Act
            ViewResult? result = target.Checkout(order) as ViewResult;

            // Assert - check that the order hasn't been stored 
            mock.Verify(m => m.SaveOrder(It.IsAny<Order>()), Times.Never);
            // Assert - check that the method is returning the default view
            Assert.True(string.IsNullOrEmpty(result?.ViewName));
            // Assert - check that I am passing an invalid model to the view
            Assert.False(result?.ViewData.ModelState.IsValid);
        }

        [Fact]
        public void Cannot_Checkout_Invalid_ShippingDetails() {

            // Arrange - create a mock order repository
            Mock<IOrderRepository> mock = new Mock<IOrderRepository>();
            // Arrange - create a cart with one item
            Cart cart = new Cart();
            cart.AddItem(new Product(), 1);
            // Arrange - create a mock logger and Stripe service
            var mockLogger = new Mock<ILogger<OrderController>>();
            var mockStripeService = new Mock<IStripePaymentService>();
            // Arrange - create an instance of the controller
            OrderController target = new OrderController(
                mock.Object,
                cart,
                mockLogger.Object,
                mockStripeService.Object);
            // Arrange - add an error to the model
            target.ModelState.AddModelError("error", "error");

            // Act - try to checkout
            ViewResult? result = target.Checkout(new Order()) as ViewResult;

            // Assert - check that the order hasn't been passed stored
            mock.Verify(m => m.SaveOrder(It.IsAny<Order>()), Times.Never);
            // Assert - check that the method is returning the default view
            Assert.True(string.IsNullOrEmpty(result?.ViewName));
            // Assert - check that I am passing an invalid model to the view
            Assert.False(result?.ViewData.ModelState.IsValid);
        }

        [Fact]
        public void Can_Checkout_And_Submit_Order() {
            // Arrange - create a mock order repository
            Mock<IOrderRepository> mock = new Mock<IOrderRepository>();
            // Arrange - create a cart with one item
            Cart cart = new Cart();
            cart.AddItem(new Product(), 1);
            // Arrange - create a mock logger and Stripe service
            var mockLogger = new Mock<ILogger<OrderController>>();
            var mockStripeService = new Mock<IStripePaymentService>();
            mockStripeService.Setup(s => s.CreateCheckoutSession(
                    It.IsAny<Order>(),
                    It.IsAny<IEnumerable<CartLine>>(),
                    It.IsAny<string>()))
                .Returns(new Stripe.Checkout.Session {
                    Id = "test_session",
                    Url = "https://example.com/checkout"
                });
            // Arrange - create an instance of the controller
            OrderController target = new OrderController(
                mock.Object,
                cart,
                mockLogger.Object,
                mockStripeService.Object);

            // Arrange - provide a fake HttpContext so Request.Scheme/Host are available
            target.ControllerContext = new ControllerContext {
                HttpContext = new DefaultHttpContext {
                    Request = {
                        Scheme = "https",
                        Host = new HostString("testhost")
                    }
                }
            };

            // Act - try to checkout
            StatusCodeResult? result =
                    target.Checkout(new Order()) as StatusCodeResult;

            // Assert - check that the order has been stored at least once
            mock.Verify(m => m.SaveOrder(It.IsAny<Order>()), Times.AtLeastOnce);
            // Assert - check that the method is returning a 303 redirect to Stripe
            Assert.Equal(303, result?.StatusCode);
        }
    }
}
