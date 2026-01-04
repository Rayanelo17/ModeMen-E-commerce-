using ModeMen.Domain.Entities;

namespace ModeMen.Web.Services;

public class CartItem
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Size { get; set; }
    public string? Color { get; set; }
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class Cart
{
    public List<CartItem> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.UnitPrice * i.Quantity);
}

