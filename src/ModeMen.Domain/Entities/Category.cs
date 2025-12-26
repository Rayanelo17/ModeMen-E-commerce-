using System.ComponentModel.DataAnnotations;

namespace ModeMen.Domain.Entities;

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Slug { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

