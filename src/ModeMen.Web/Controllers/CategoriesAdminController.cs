using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Web.Controllers;

[Authorize(Roles = IdentitySeed.RoleAdmin)]
[Route("CategoriesAdmin")]
public class CategoriesAdminController : Controller
{
    private const string AllowedCategoryName = "Homme";
    private const string AllowedCategorySlug = "homme";

    private readonly AppDbContext _db;
    public CategoriesAdminController(AppDbContext db) => _db = db;

    private static bool IsAllowedCategory(Category c)
        => string.Equals(c.Name?.Trim(), AllowedCategoryName, StringComparison.OrdinalIgnoreCase)
           || string.Equals(c.Slug?.Trim(), AllowedCategorySlug, StringComparison.OrdinalIgnoreCase);

    private static void ForceAllowedCategory(Category c)
    {
        c.Name = AllowedCategoryName;
        c.Slug = AllowedCategorySlug;
    }

    [HttpGet("")]
     public async Task<IActionResult> Index()
    {
        var items = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        return View(items);
    }

    [HttpGet("Create")]
     public IActionResult Create() => View(new Category());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category model)
    {
        // Men-only site: only category "Homme" is allowed.
        if (!IsAllowedCategory(model))
        {
            ModelState.AddModelError(nameof(Category.Name), "Ce site est réservé aux hommes : seule la catégorie 'Homme' est autorisée.");
        }

        if (!ModelState.IsValid) return View(model);

        ForceAllowedCategory(model);
        _db.Categories.Add(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Catégorie créée";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id}")]
     public async Task<IActionResult> Edit(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        return View(cat);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (id != model.Id) return BadRequest();

        // Men-only site: only category "Homme" is allowed.
        if (!IsAllowedCategory(model))
        {
            ModelState.AddModelError(nameof(Category.Name), "Ce site est réservé aux hommes : seule la catégorie 'Homme' est autorisée.");
        }

        if (!ModelState.IsValid) return View(model);

        var existing = await _db.Categories.FindAsync(id);
        if (existing == null) return NotFound();

        ForceAllowedCategory(existing);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Catégorie mise à jour";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Delete/{id}")]
     public async Task<IActionResult> Delete(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        return View(cat);
    }

    [HttpPost("Delete/{id}"), ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();

        // Men-only site: category "Homme" cannot be deleted.
        if (IsAllowedCategory(cat))
        {
            TempData["Notice"] = "La catégorie 'Homme' ne peut pas être supprimée.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Catégorie supprimée";
        return RedirectToAction(nameof(Index));
    }
}

