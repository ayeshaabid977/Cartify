using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Cartify.Data;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalProducts = _context.Products.Count();
        ViewBag.TotalCategories = _context.Categories.Count();
        ViewBag.TotalOrders = _context.Orders.Count();
        ViewBag.TotalRevenue = _context.Orders
            .Where(o => o.Status != "Cancelled")
            .Sum(o => o.TotalAmount);

        var recentOrders = _context.Orders
            .OrderByDescending(o => o.OrderDate)
            .Take(5)
            .ToList();

        return View(recentOrders);
    }
}