using System.Net.Http.Json;
using CustomerPortal.Models;

namespace CustomerPortal.Services;

public sealed class OrderApiClient(HttpClient httpClient, Microsoft.Extensions.Options.IOptions<CustomerPortalOptions> options)
{
    private readonly string _baseUrl = options.Value.BaseUrl.TrimEnd('/');

    public async Task<IReadOnlyList<ProductViewModel>> GetProductsAsync(CancellationToken cancellationToken)
    {
        return await httpClient.GetFromJsonAsync<List<ProductViewModel>>($"{_baseUrl}/api/products", cancellationToken) ?? [];
    }

    public async Task<ProductViewModel?> GetProductAsync(Guid id, CancellationToken cancellationToken)
    {
        var products = await GetProductsAsync(cancellationToken);
        return products.FirstOrDefault(product => product.Id == id);
    }

    public async Task<CheckoutResponseViewModel?> CheckoutAsync(CheckoutInputModel checkout, IReadOnlyList<CartItemViewModel> items, Guid customerId, CancellationToken cancellationToken)
    {
        var payload = new
        {
            customerId,
            customerName = checkout.CustomerName,
            customerEmail = checkout.CustomerEmail,
            currency = checkout.Currency,
            paymentMethodToken = checkout.PaymentMethodToken,
            cardLast4 = checkout.CardLast4,
            shippingAddress = new
            {
                line1 = checkout.ShippingAddress.Line1,
                line2 = checkout.ShippingAddress.Line2,
                city = checkout.ShippingAddress.City,
                state = checkout.ShippingAddress.State,
                postalCode = checkout.ShippingAddress.PostalCode,
                country = checkout.ShippingAddress.Country
            },
            items = items.Select(item => new
            {
                productId = item.ProductId,
                productName = item.ProductName,
                unitPrice = item.UnitPrice,
                quantity = item.Quantity
            }).ToArray()
        };

        var response = await httpClient.PostAsJsonAsync($"{_baseUrl}/api/orders/checkout", payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CheckoutResponseViewModel>(cancellationToken);
    }

    public async Task<IReadOnlyList<OrderListItemViewModel>> GetCustomerOrdersAsync(Guid customerId, CancellationToken cancellationToken)
    {
        return await httpClient.GetFromJsonAsync<List<OrderListItemViewModel>>($"{_baseUrl}/api/customers/{customerId}/orders", cancellationToken) ?? [];
    }

    public Task<OrderDetailsViewModel?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken)
        => httpClient.GetFromJsonAsync<OrderDetailsViewModel>($"{_baseUrl}/api/orders/{orderId}", cancellationToken);

    public Task<OrderStatusViewModel?> GetOrderStatusAsync(Guid orderId, CancellationToken cancellationToken)
        => httpClient.GetFromJsonAsync<OrderStatusViewModel>($"{_baseUrl}/api/orders/{orderId}/status", cancellationToken);
}
