using Cartify.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cartify.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize]
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var userEmail = User.Identity!.Name;

            var orders = await _context.Orders
                .Where(o => o.UserEmail == userEmail)
                .ToListAsync();

            ViewBag.TotalOrders = orders.Count;

            ViewBag.TotalSpent = orders
                .Where(o => o.Status != "Cancelled")
                .Sum(o => o.TotalAmount);

            ViewBag.UserEmail = User.Identity?.Name;

            ViewBag.FirstLetter = User.Identity?.Name?
                .Substring(0, 1)
                .ToUpper();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [Authorize]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var userEmail = User.Identity?.Name;

            var order = await _context.Orders
                .FirstOrDefaultAsync(o =>
                    o.Id == id &&
                    o.UserEmail == userEmail);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Pending" ||
                order.Status == "Processing")
            {
                order.Status = "Cancelled";

                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}