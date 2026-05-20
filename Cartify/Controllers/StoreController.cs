using Cartify.Models;
using Newtonsoft.Json;
using Cartify.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace Cartify.Controllers
{
    public class StoreController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StoreController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string GetCartKey()
        {
            return User.Identity != null && User.Identity.IsAuthenticated
                ? $"Cart_{User.Identity.Name}"
                : "Cart_Guest";
        }

        public async Task<IActionResult> Index(string searchString, int? categoryId)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.IsAvailable == true)
                .AsQueryable();

            // Search filter
            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(p =>
                    p.Name.Contains(searchString) && p.IsAvailable == true);
            }

            // Category filter
            if (categoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == categoryId && p.IsAvailable == true);
            }

            // Send categories to view
            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.SelectedCategory = categoryId;

            return View(await products.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        public async Task<IActionResult> AddToCart(int id)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            List<CartItem> cart;

            var sessionCart = HttpContext.Session.GetString(GetCartKey());

            if (sessionCart != null)
            {
                cart = JsonConvert.DeserializeObject<List<CartItem>>(sessionCart);
            }
            else
            {
                cart = new List<CartItem>();
            }

            var existingItem = cart.FirstOrDefault(c => c.ProductId == id);

            if (existingItem != null)
            {
                existingItem.Quantity++;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = 1,
                    ImageUrl = product.ImageUrl
                });
            }

            HttpContext.Session.SetString(GetCartKey(), JsonConvert.SerializeObject(cart));

            return RedirectToAction("Index");
        }

        public IActionResult Cart()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            List<CartItem> cart = new List<CartItem>();

            var sessionCart = HttpContext.Session.GetString(GetCartKey());

            if (sessionCart != null)
            {
                cart = JsonConvert.DeserializeObject<List<CartItem>>(sessionCart);
            }

            return View(cart);
        }

        public IActionResult RemoveFromCart(int id)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var sessionCart = HttpContext.Session.GetString(GetCartKey());

            if (sessionCart != null)
            {
                var cart = JsonConvert.DeserializeObject<List<CartItem>>(sessionCart);

                var item = cart.FirstOrDefault(c => c.ProductId == id);

                if (item != null)
                {
                    cart.Remove(item);
                }

                HttpContext.Session.SetString(GetCartKey(), JsonConvert.SerializeObject(cart));
            }

            return RedirectToAction("Cart");
        }

        [Authorize]
        public IActionResult Checkout()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var userEmail = User.Identity?.Name;

            var previousOrder = _context.Orders
                .Where(o => o.UserEmail == userEmail)
                .OrderByDescending(o => o.OrderDate)
                .FirstOrDefault();

            var order = new Order();

            if (previousOrder != null)
            {
                order.CustomerName = previousOrder.CustomerName;
                order.Address = previousOrder.Address;
                order.PhoneNumber = previousOrder.PhoneNumber;
            }

            return View(order);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(Order order)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var sessionCart = HttpContext.Session.GetString(GetCartKey());

            if (sessionCart == null)
            {
                return RedirectToAction("Cart");
            }

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(sessionCart);

            if (!cart.Any())
            {
                return RedirectToAction("Cart");
            }

            foreach (var item in cart)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                if (product == null || product.StockQuantity < item.Quantity)
                {
                    TempData["Error"] = $"{item.ProductName} is out of stock or insufficient stock.";
                    return RedirectToAction("Cart");
                }
            }

            order.TotalAmount = cart.Sum(x => x.Price * x.Quantity);

            order.Status = "Pending";
            order.OrderDate = DateTime.Now;
            order.UserEmail = User.Identity?.Name;

            order.OrderItems = cart.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Price = item.Price,
                Quantity = item.Quantity
            }).ToList();

            foreach (var item in cart)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                if (product != null)
                {
                    product.StockQuantity -= item.Quantity;

                    if (product.StockQuantity < 0)
                    {
                        product.StockQuantity = 0;
                    }
                }
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove(GetCartKey());

            return RedirectToAction("OrderSuccess");
        }

        public async Task<IActionResult> OrderSuccess()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var userEmail = User.Identity?.Name;

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.UserEmail == userEmail)
                .OrderByDescending(o => o.OrderDate)
                .FirstOrDefaultAsync();

            return View(order);
        }
    }
}