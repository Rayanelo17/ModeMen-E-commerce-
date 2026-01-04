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
            .Include(p => p.Images)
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
    public async Task<IActionResult> Create(Product model, IFormFile? imageFile, [FromServices] IWebHostEnvironment env)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync();
            return View(model);
        }
        _db.Products.Add(model);
        await _db.SaveChangesAsync(); // Save to get Id

        // Handle Image Upload
        if (imageFile != null && imageFile.Length > 0)
        {
            try
            {
                var fileName = $"{model.Id}_{Guid.NewGuid()}{Path.GetExtension(imageFile.FileName)}";
                var uploadPath = Path.Combine(env.WebRootPath, "images", "products");
                Directory.CreateDirectory(uploadPath);
                var filePath = Path.Combine(uploadPath, fileName);
                
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                var img = new ProductImage
                {
                    ProductId = model.Id,
                    Url = $"/images/products/{fileName}",
                    SortOrder = 0
                };
                _db.ProductImages.Add(img);
                await _db.SaveChangesAsync();
            }
            catch(Exception ex) 
            {
                // Should log error, but for now just continue
            }
        }

        TempData["Success"] = "Produit créé avec succès.";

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

