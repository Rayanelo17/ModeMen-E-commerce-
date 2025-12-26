using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("ProductImagesAdmin")]
public class ProductImagesAdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    public ProductImagesAdminController(AppDbContext db, IWebHostEnvironment env)
    { _db = db; _env = env; }

    [HttpGet("")]
     public async Task<IActionResult> Index(int productId)
    {
        var product = await _db.Products.Include(p=>p.Images).FirstOrDefaultAsync(p=>p.Id==productId);
        if (product == null) return NotFound();
        ViewBag.Product = product;
        return View(product.Images.OrderBy(i=>i.SortOrder).ToList());
    }

    [HttpGet("Create")]
     public async Task<IActionResult> Create(int productId)
    {
        var product = await _db.Products.FindAsync(productId);
        if (product == null) return NotFound();
        ViewBag.Product = product;
        return View(new ProductImage { ProductId = productId, SortOrder = 1 });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductImage model, IFormFile? image)
    {
        var product = await _db.Products.FindAsync(model.ProductId);
        if (product == null) return NotFound();
        if (image != null)
        {
            var rel = await SaveImageAsync(image);
            if (rel == null) ModelState.AddModelError(string.Empty, "Image invalide (PNG/JPG 5 Mo max)"); else model.Url = rel;
        }
        if (string.IsNullOrWhiteSpace(model.Url)) ModelState.AddModelError(string.Empty, "Image requise");
        if (!ModelState.IsValid)
        { ViewBag.Product = product; return View(model); }
        _db.ProductImages.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Image ajoutée";
        return RedirectToAction(nameof(Index), new { productId = model.ProductId });
    }

    [HttpGet("Edit/{id}")]
     public async Task<IActionResult> Edit(int id)
    {
        var img = await _db.ProductImages.FindAsync(id);
        if (img == null) return NotFound();
        ViewBag.Product = await _db.Products.FindAsync(img.ProductId);
        return View(img);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductImage model, IFormFile? image)
    {
        if (id != model.Id) return BadRequest();
        if (image != null)
        {
            var rel = await SaveImageAsync(image);
            if (rel != null) model.Url = rel; else ModelState.AddModelError(string.Empty, "Image invalide (PNG/JPG 5 Mo max)");
        }
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Image mise à jour";
        return RedirectToAction(nameof(Index), new { productId = model.ProductId });
    }

    [HttpGet("Delete/{id}")]
     public async Task<IActionResult> Delete(int id)
    {
        var img = await _db.ProductImages.Include(i=>i.Product).FirstOrDefaultAsync(i=>i.Id==id);
        if (img == null) return NotFound();
        ViewBag.Product = img.Product;
        return View(img);
    }

    [HttpPost("Delete/{id}"), ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var img = await _db.ProductImages.FindAsync(id);
        if (img == null) return NotFound();
        var pid = img.ProductId;
        _db.ProductImages.Remove(img);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Image supprimée";
        return RedirectToAction(nameof(Index), new { productId = pid });
    }

    private async Task<string?> SaveImageAsync(IFormFile image)
    {
        if (image.Length == 0 || image.Length > 5 * 1024 * 1024) return null;
        var contentTypes = new[] { "image/jpeg", "image/png" };
        if (!contentTypes.Contains(image.ContentType)) return null;
        var ext = image.ContentType == "image/png" ? ".png" : ".jpg";
        var fileName = $"img_{Guid.NewGuid():N}{ext}";
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var dir = Path.Combine(webRoot, "images", "products");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await image.CopyToAsync(stream);
        return $"/images/products/{fileName}";
    }
}

