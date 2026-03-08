using SportsStore.Models;
using Stripe.Checkout;

namespace SportsStore.Services {

    public interface IStripePaymentService {

        Session CreateCheckoutSession(Order order, IEnumerable<CartLine> cartLines, string domain);
        Session GetSession(string sessionId);
    }
}

