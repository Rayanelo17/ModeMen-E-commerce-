using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("ProductTypesAdmin")]
public class ProductTypesAdminController : Controller
{
    private readonly AppDbContext _db;
    public ProductTypesAdminController(AppDbContext db) => _db = db;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var items = await _db.ProductTypes.OrderBy(t => t.Name).ToListAsync();
        return View(items);
    }

    [HttpGet("Create")]
    public IActionResult Create() => View(new ProductType());

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductType model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.ProductTypes.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Type créé";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        var type = await _db.ProductTypes.FindAsync(id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductType model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Type mis à jour";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var type = await _db.ProductTypes.FindAsync(id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost("Delete/{id}"), ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var type = await _db.ProductTypes.FindAsync(id);
        if (type == null) return NotFound();

        // If products are assigned, block deletion.
        var inUse = await _db.Products.AnyAsync(p => p.ProductTypeId == id);
        if (inUse)
        {
            TempData["Notice"] = "Impossible de supprimer: ce type est utilisé par des produits.";
            return RedirectToAction(nameof(Index));
        }

        _db.ProductTypes.Remove(type);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Type supprimé";
        return RedirectToAction(nameof(Index));
    }
}

