using CustomerPortal.Models;

namespace CustomerPortal.Services;

public sealed class ShoppingCartState
{
    private readonly List<CartItemViewModel> _items = [];

    public Guid CustomerId { get; } = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    public IReadOnlyList<CartItemViewModel> Items => _items;

    public decimal TotalAmount => _items.Sum(item => item.LineTotal);

    public event Action? Changed;

    public void Add(ProductViewModel product)
    {
        var existing = _items.FirstOrDefault(item => item.ProductId == product.Id);
        if (existing is null)
        {
            _items.Add(new CartItemViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = 1
            });
        }
        else
        {
            existing.Quantity += 1;
        }

        Changed?.Invoke();
    }

    public void Remove(Guid productId)
    {
        _items.RemoveAll(item => item.ProductId == productId);
        Changed?.Invoke();
    }

    public void SetQuantity(Guid productId, int quantity)
    {
        var item = _items.FirstOrDefault(entry => entry.ProductId == productId);
        if (item is null)
        {
            return;
        }

        if (quantity <= 0)
        {
            _items.Remove(item);
        }
        else
        {
            item.Quantity = quantity;
        }

        Changed?.Invoke();
    }

    public void Clear()
    {
        _items.Clear();
        Changed?.Invoke();
    }
}
