using System.ComponentModel.DataAnnotations;

namespace ModeMen.Domain.Entities;

public class ProductType
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty; // e.g., "Pantalon", "Veste"

    [Required, MaxLength(100)]
    public string Slug { get; set; } = string.Empty; // e.g., "pantalon", "veste"

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

