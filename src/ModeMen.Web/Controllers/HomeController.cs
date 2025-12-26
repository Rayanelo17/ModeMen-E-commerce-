using Microsoft.AspNetCore.Mvc;

namespace ModeMen.Web.Controllers;

public class HomeController : Controller
{
    private readonly ModeMen.Infrastructure.Services.ICatalogService _catalog;

    public HomeController(ModeMen.Infrastructure.Services.ICatalogService catalog)
    {
        _catalog = catalog;
    }

    public async Task<IActionResult> Index()
    {
        // 1. Fetch Featured Products (Fallback to all if no specific featured logic exists yet)
        var allProducts = await _catalog.GetProductsAsync(null, null);
        var featuredProducts = allProducts.Take(8).ToList(); // Main Featured

        // 2. Fetch "New Arrivals" (Just taking the last 4 for now as an example, or random)
        var newArrivals = allProducts.OrderByDescending(p => p.Id).Take(4).ToList();

        // Pass data to view via Tuple or ViewModel. 
        // Explicitly casting to IEnumerable to match the View's model definition exactly
        return View(((IEnumerable<ModeMen.Domain.Entities.Product>)featuredProducts, (IEnumerable<ModeMen.Domain.Entities.Product>)newArrivals));
    }

    public IActionResult Privacy() => View();
}

