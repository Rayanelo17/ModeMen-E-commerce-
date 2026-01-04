using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ModeMen.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<VariantAttribute> VariantAttributes => Set<VariantAttribute>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Category>(b =>
        {
            b.Property(c => c.Name).IsRequired().HasMaxLength(200);
            b.Property(c => c.Slug).HasMaxLength(200);
        });

        builder.Entity<ProductType>(b =>
        {
            b.Property(t => t.Name).IsRequired().HasMaxLength(100);
            b.Property(t => t.Slug).IsRequired().HasMaxLength(100);
            b.HasIndex(t => t.Name).IsUnique();
            b.HasIndex(t => t.Slug).IsUnique();
        });

        builder.Entity<Product>(b =>
        {
            b.Property(p => p.Name).IsRequired().HasMaxLength(200);
            b.Property(p => p.Price).HasColumnType("decimal(18,2)");
            b.Property(p => p.SKU).HasMaxLength(100);
            b.HasIndex(p => p.Name);
            b.HasIndex(p => p.CategoryId);
            b.HasIndex(p => p.BrandId);
            b.HasIndex(p => p.ProductTypeId);
            b.HasIndex(p => p.SKU).IsUnique().HasFilter("[SKU] IS NOT NULL");
            b.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.SetNull);
            b.HasOne(p => p.ProductType)
                .WithMany(t => t.Products)
                .HasForeignKey(p => p.ProductTypeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ProductVariant>(b =>
        {
            b.Property(v => v.Size).HasMaxLength(20);
            b.Property(v => v.Color).HasMaxLength(50);
            b.Property(v => v.PriceOverride).HasColumnType("decimal(18,2)");
            b.HasIndex(v => new { v.ProductId, v.Size, v.Color }).IsUnique();
            b.HasOne(v => v.Product).WithMany(p => p.Variants).HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ProductImage>(b =>
        {
            b.Property(i => i.Url).IsRequired().HasMaxLength(1000);
            b.HasIndex(i => new { i.ProductId, i.SortOrder });
            b.HasOne(i => i.Product).WithMany(p => p.Images).HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Order>(b =>
        {
            b.Property(o => o.Total).HasColumnType("decimal(18,2)");
            b.HasIndex(o => o.CreatedAt);
            b.HasIndex(o => o.UserId);
            b.HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
        });

        builder.Entity<OrderItem>(b =>
        {
            b.Property(i => i.UnitPrice).HasColumnType("decimal(18,2)");
            b.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

