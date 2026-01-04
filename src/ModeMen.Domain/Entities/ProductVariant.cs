namespace ModeMen.Domain.Entities;

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public string Size { get; set; } = string.Empty; // S, M, L, XL
    public string Color { get; set; } = string.Empty; // e.g., "Noir", "Bleu"

    public string? SKU { get; set; }
    public int StockQuantity { get; set; }
    public decimal? PriceOverride { get; set; } // if null, use Product.Price

    public ICollection<VariantAttribute> Attributes { get; set; } = new List<VariantAttribute>();
}

