using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModeMen.Infrastructure.Data;
using ModeMen.Domain.Entities;

namespace ModeMen.Web.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var username = User.Identity?.Name;
        if (string.IsNullOrEmpty(username)) return Redirect("/Identity/Account/Login");

        var orders = await _db.Orders
            .Where(o => o.UserId == username)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var username = User.Identity?.Name;
        if (string.IsNullOrEmpty(username)) return Redirect("/Identity/Account/Login");

        var order = await _db.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null) return NotFound();

        // Security check: ensure the order belongs to the logged-in user
        if (order.UserId != username)
        {
            return Forbid();
        }

        return View(order);
    }
}
