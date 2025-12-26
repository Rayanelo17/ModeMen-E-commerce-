using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModeMen.Infrastructure.Identity;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("Admin")]
public class AdminController : Controller
{
    private readonly ModeMen.Infrastructure.Data.AppDbContext _db;
    public AdminController(ModeMen.Infrastructure.Data.AppDbContext db) { _db = db; }

    [HttpGet("")]
    public IActionResult Index()
    {
        var vm = new ModeMen.Web.Models.Admin.DashboardViewModel
        {
            ProductsCount = _db.Products.Count(),
            CategoriesCount = _db.Categories.Count(),
            OrdersCount = _db.Orders.Count(),
            LowStockCount = _db.Products.Count(p => p.StockQuantity <= 3)
        };
        vm.RecentOrders = _db.Orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .Select(o => new ModeMen.Web.Models.Admin.RecentOrderVm
            {
                Id = o.Id,
                CustomerName = o.CustomerName,
                Email = o.Email,
                Total = o.Total,
                CreatedAt = o.CreatedAt
            }).ToList();
        return View(vm);
    }
}

