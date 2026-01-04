using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("OrdersAdmin")]
public class OrdersAdminController : Controller
{
    private readonly AppDbContext _db;
    public OrdersAdminController(AppDbContext db) { _db = db; }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Orders.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(o => o.CustomerName.Contains(q) || o.Email.Contains(q));
        }
        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Take(100)
            .ToListAsync();
        ViewBag.Query = q;
        return View(orders);
    }

    [HttpGet("Details/{id}")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();
        return View(order);
    }
}

