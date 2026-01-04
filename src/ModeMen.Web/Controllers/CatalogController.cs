using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace ModeMen.Web.Controllers;

public class CatalogController : Controller
{
    private readonly ICatalogService _catalog;
    public CatalogController(ICatalogService catalog) => _catalog = catalog;

    public async Task<IActionResult> Index(int? categoryId, string? search, string? sortBy, string? sortDir, int page = 1, int pageSize = 12, string? size = null, string? color = null, int? brandId = null, decimal? minPrice = null, decimal? maxPrice = null, string? categorySlug = null, string? type = null)
    { 
        // "type" is the ProductType slug (e.g., "pantalon", "veste").
        var categories = await _catalog.GetCategoriesAsync();
        if (!string.IsNullOrWhiteSpace(categorySlug) && !categoryId.HasValue)
        {
            var cat = categories.FirstOrDefault(c => string.Equals(c.Slug, categorySlug, StringComparison.OrdinalIgnoreCase) || string.Equals(c.Name, categorySlug, StringComparison.OrdinalIgnoreCase));
            if (cat != null) categoryId = cat.Id;
        }
        var brands = await _catalog.GetBrandsAsync();
        var types = await _catalog.GetProductTypesAsync();
        var facets = await _catalog.GetVariantFacetsAsync(categoryId);
        var paged = await _catalog.GetProductsPagedAsync(categoryId, search, sortBy, sortDir, page, pageSize, size, color, brandId, minPrice, maxPrice, type);
        ViewBag.Types = types;
        ViewBag.Type = type;
        ViewBag.Categories = categories;
        ViewBag.SelectedCategoryId = categoryId;
        ViewBag.Search = search;
        ViewBag.SortBy = sortBy;
        ViewBag.SortDir = sortDir;
        ViewBag.Size = size; ViewBag.Color = color; ViewBag.BrandId = brandId; ViewBag.MinPrice = minPrice; ViewBag.MaxPrice = maxPrice;
        ViewBag.Brands = brands;
        ViewBag.Sizes = facets.sizes;
        ViewBag.Colors = facets.colors;
        return View(paged);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _catalog.GetProductAsync(id);
        if (product == null) return NotFound();

        // Fetch related products (Same category, excluding current)
        // Note: Ideally moving this to a service method GetRelatedProductsAsync(id)
        // Fetch related products (Same category, excluding current)
        // Note: Ideally moving this to a service method GetRelatedProductsAsync(id)
        var related = new List<Product>();
        
        // CategoryId is required (int), so we can just use it.
        if (product.CategoryId.HasValue && product.CategoryId.Value > 0)
        {
            var categoryProducts = await _catalog.GetProductsAsync(product.CategoryId, null);
            related = categoryProducts.Where(p => p.Id != id).Take(4).ToList();
        }
        else
        {
            // Fallback if CategoryId is invalid (e.g. 0)
             var all = await _catalog.GetProductsAsync(null, null);
             related = all.Where(p => p.Id != id).Take(4).ToList();
        }
        
        ViewBag.RelatedProducts = related;

        return View(product);
    }
}

