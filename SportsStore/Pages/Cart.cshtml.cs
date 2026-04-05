using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SportsStore.Infrastructure;
using SportsStore.Models;

namespace SportsStore.Pages {

    public class CartModel : PageModel {
        private IStoreRepository repository;
        private readonly ILogger<CartModel> logger;

        public CartModel(IStoreRepository repo, Cart cartService, ILogger<CartModel> logger) {
            repository = repo;
            Cart = cartService;
            this.logger = logger;
        }

        public Cart Cart { get; set; }
        public string ReturnUrl { get; set; } = "/";

        public void OnGet(string returnUrl) {
            ReturnUrl = returnUrl ?? "/";
        }

        public IActionResult OnPost(long productId, string returnUrl) {
            Product? product = repository.Products
                .FirstOrDefault(p => p.ProductID == productId);
            if (product != null) {
                Cart.AddItem(product, 1);
                logger.LogInformation("Product {ProductId} added to cart with {Quantity} total items",
                    product.ProductID,
                    Cart.Lines.Sum(l => l.Quantity));
            }
            return RedirectToPage(new { returnUrl = returnUrl });
        }

        public IActionResult OnPostRemove(long productId, string returnUrl) {
            Cart.RemoveLine(Cart.Lines.First(cl =>
                cl.Product.ProductID == productId).Product);
            logger.LogInformation("Product {ProductId} removed from cart", productId);
            return RedirectToPage(new { returnUrl = returnUrl });
        }
    }
}
