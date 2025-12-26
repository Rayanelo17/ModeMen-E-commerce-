using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Text.RegularExpressions;


namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("ProductsAdmin")]
public class ProductsAdminController : Controller
{
    private readonly AppDbContext _db;
    
    public ProductsAdminController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var items = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.ProductType)
            .OrderBy(p => p.Name)
            .ToListAsync();
        return View(items);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        return View(new Product());
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            return View(model);
        }
        _db.Products.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Produit créé. Ajoutez maintenant les variantes (tailles/couleurs).";

        // After creating a product, guide admin to variants management.
        return Redirect($"/VariantsAdmin?productId={model.Id}");
    }

    [HttpGet("Edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();
        await PopulateCategoriesAsync();
        return View(product);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            return View(model);
        }
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Produit mis à jour";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return NotFound();
        return View(product);
    }

    [HttpPost("Delete/{id}"), ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return NotFound();
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Produit supprimé";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync()
    {
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
        ViewBag.ProductTypes = new SelectList(await _db.ProductTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name");
    }

    // Image management has moved to ProductImagesAdmin. No image upload in ProductsAdmin.
}

