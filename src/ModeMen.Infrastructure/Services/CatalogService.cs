using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Infrastructure.Services;

public interface ICatalogService
{
    Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default);
    Task<List<Product>> GetProductsAsync(int? categoryId = null, string? search = null, CancellationToken ct = default);
    Task<PagedResult<Product>> GetProductsPagedAsync(int? categoryId, string? search, string? sortBy, string? sortDir, int page, int pageSize, string? size = null, string? color = null, int? brandId = null, decimal? minPrice = null, decimal? maxPrice = null, string? typeSlug = null, CancellationToken ct = default);
    Task<Product?> GetProductAsync(int id, CancellationToken ct = default);
    Task<List<Brand>> GetBrandsAsync(CancellationToken ct = default);
    Task<List<ProductType>> GetProductTypesAsync(CancellationToken ct = default);
    Task<(List<string> sizes, List<string> colors)> GetVariantFacetsAsync(int? categoryId = null, CancellationToken ct = default);
}

public class CatalogService : ICatalogService
{
    private readonly AppDbContext _db;

    public CatalogService(AppDbContext db) => _db = db;

    public Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default)
        => _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<List<Product>> GetProductsAsync(int? categoryId = null, string? search = null, CancellationToken ct = default)
    {
        var query = BaseQuery(categoryId, search);
        return await query.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<PagedResult<Product>> GetProductsPagedAsync(int? categoryId, string? search, string? sortBy, string? sortDir, int page, int pageSize, string? size = null, string? color = null, int? brandId = null, decimal? minPrice = null, decimal? maxPrice = null, string? typeSlug = null, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize <= 0 || pageSize > 100) pageSize = 12;
        var query = BaseQuery(categoryId, search);

        // Apply optional filters
        if (!string.IsNullOrWhiteSpace(typeSlug))
            query = query.Where(p => p.ProductType != null && p.ProductType.Slug == typeSlug);
        if (brandId is int bid)
            query = query.Where(p => p.BrandId == bid);
        if (!string.IsNullOrWhiteSpace(size))
            query = query.Where(p => p.Variants.Any(v => v.Size == size));
        if (!string.IsNullOrWhiteSpace(color))
            query = query.Where(p => p.Variants.Any(v => v.Color == color));
        if (minPrice.HasValue)
        {
            var min = minPrice.Value;
            query = query.Where(p =>
                (!p.Variants.Any() && p.Price >= min) ||
                (p.Variants.Any(v => (v.PriceOverride ?? p.Price) >= min))
            );
        }
        if (maxPrice.HasValue)
        {
            var max = maxPrice.Value;
            query = query.Where(p =>
                (!p.Variants.Any() && p.Price <= max) ||
                (p.Variants.Any(v => (v.PriceOverride ?? p.Price) <= max))
            );
        }

        bool desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy?.ToLowerInvariant()) switch
        {
            "price" => desc ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
            "name" => desc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            _ => desc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
        };

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Product> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public Task<Product?> GetProductAsync(int id, CancellationToken ct = default)
        => _db.Products.AsNoTracking().Include(p => p.Category).Include(p=>p.Variants).Include(p=>p.Images).Include(p=>p.Brand)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<List<Brand>> GetBrandsAsync(CancellationToken ct = default)
        => _db.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct);

    public Task<List<ProductType>> GetProductTypesAsync(CancellationToken ct = default)
        => _db.ProductTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct);

    public async Task<(List<string> sizes, List<string> colors)> GetVariantFacetsAsync(int? categoryId = null, CancellationToken ct = default)
    {
        var variants = _db.ProductVariants.AsNoTracking().AsQueryable();
        if (categoryId is int cid)
            variants = variants.Where(v => _db.Products.Any(p => p.Id == v.ProductId && p.CategoryId == cid));
        var sizes = await variants.Select(v => v.Size).Distinct().OrderBy(s => s).ToListAsync(ct);
        var colors = await variants.Select(v => v.Color).Distinct().OrderBy(s => s).ToListAsync(ct);
        return (sizes, colors);
    }

    private IQueryable<Product> BaseQuery(int? categoryId, string? search)
    {
        var query = _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.ProductType)
            .Include(p => p.Images)
            .Include(p => p.Variants)
            .Where(p => p.IsActive);
        if (categoryId is int cid)
            query = query.Where(p => p.CategoryId == cid);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));
        return query;
    }
}

