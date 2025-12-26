using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("VariantsAdmin")]
public class VariantsAdminController : Controller
{
    private readonly AppDbContext _db;
    public VariantsAdminController(AppDbContext db) => _db = db;

    [HttpGet("")]
     public async Task<IActionResult> Index(int productId)
    {
        var product = await _db.Products.Include(p=>p.Variants).FirstOrDefaultAsync(p=>p.Id==productId);
        if (product == null) return NotFound();
        ViewBag.Product = product;
        return View(product.Variants.OrderBy(v=>v.Size).ThenBy(v=>v.Color).ToList());
    }

    [HttpGet("Create")] 
     public async Task<IActionResult> Create(int productId)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();
        ViewBag.Product = product;
        return View(new ProductVariant { ProductId = productId });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductVariant model)
    {
        var product = await _db.Products.FindAsync(model.ProductId);
        if (product == null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.Product = product;
            return View(model);
        }
        _db.ProductVariants.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Variante créée";
        return RedirectToAction(nameof(Index), new { productId = model.ProductId });
    }

    [HttpGet("Edit/{id}")]
     public async Task<IActionResult> Edit(int id)
    {
        var variant = await _db.ProductVariants.FindAsync(id);
        if (variant == null) return NotFound();
        ViewBag.Product = await _db.Products.FindAsync(variant.ProductId);
        return View(variant);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductVariant model)
    {
        if (id != model.Id) return BadRequest();
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Variante mise à jour";
        return RedirectToAction(nameof(Index), new { productId = model.ProductId });
    }

    [HttpGet("Delete/{id}")]
     public async Task<IActionResult> Delete(int id)
    {
        var variant = await _db.ProductVariants.Include(v=>v.Product).FirstOrDefaultAsync(v=>v.Id==id);
        if (variant == null) return NotFound();
        ViewBag.Product = variant.Product;
        return View(variant);
    }

    [HttpPost("Delete/{id}"), ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var variant = await _db.ProductVariants.FindAsync(id);
        if (variant == null) return NotFound();
        var pid = variant.ProductId;
        _db.ProductVariants.Remove(variant);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Variante supprimée";
        return RedirectToAction(nameof(Index), new { productId = pid });
    }
}

