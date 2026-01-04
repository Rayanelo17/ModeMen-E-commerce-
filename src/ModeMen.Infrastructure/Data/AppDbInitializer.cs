using ModeMen.Domain.Entities;
using ModeMen.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ModeMen.Infrastructure.Data;

public static class AppDbInitializer
{
    public static async Task MigrateAndSeedAsync(this IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            await db.Database.MigrateAsync();
        }
        catch
        {
            // Fallback for environments without migrations applied
            await db.Database.EnsureCreatedAsync();
        }

        // Seed sample data if 'Homme' category is missing
        if (!await db.Categories.AnyAsync(c => c.Name == "Homme"))
        {
            var catH = new Category { Name = "Homme", Slug = "homme" };
            db.Categories.Add(catH);
            var brandPremium = new Brand { Name = "Premium Label" };

            // Product types (used to build men-only navigation like Pantalon/Veste/...)
            var typeChemise = new ProductType { Name = "Chemise", Slug = "chemise" };
            var typePull = new ProductType { Name = "Pull", Slug = "pull" };
            var typeJean = new ProductType { Name = "Jean", Slug = "jean" };
            var typePantalon = new ProductType { Name = "Pantalon", Slug = "pantalon" };
            var typeVeste = new ProductType { Name = "Veste", Slug = "veste" };
            var typeTshirt = new ProductType { Name = "T-shirt", Slug = "tshirt" };
            var typeBlazer = new ProductType { Name = "Blazer", Slug = "blazer" };
            var typeChaussures = new ProductType { Name = "Chaussures", Slug = "chaussures" };
            var typeAccessoires = new ProductType { Name = "Accessoires", Slug = "accessoires" };
            db.ProductTypes.AddRange(typeChemise, typePull, typeJean, typePantalon, typeVeste, typeTshirt, typeBlazer, typeChaussures, typeAccessoires);
            var brandUrban = new Brand { Name = "Urban Chic" };
            var brandClassic = new Brand { Name = "Classic Style" };
            db.Brands.AddRange(brandPremium, brandUrban, brandClassic);
            
            // Produits avec vraies images Unsplash
            var chemiseBlanche = new Product { 
                Name = "Chemise Oxford Blanche", 
                Category = catH, 
                Brand = brandClassic, 
                ProductType = typeChemise,
                Price = 449m,
                StockQuantity = 50,
                Description = "Chemise classique en coton Oxford. Coupe regular, col boutonné. Parfaite pour un look casual chic." 
            };
            var chemisenoire = new Product { 
                Name = "Chemise Noire Premium", 
                Category = catH, 
                Brand = brandPremium, 
                ProductType = typeChemise,
                Price = 499m,
                StockQuantity = 50,
                Description = "Chemise élégante en coton premium. Coupe ajustée, finitions soignées. Idéale pour toutes occasions." 
            };
            var pullCachemire = new Product { 
                Name = "Pull Col Rond Cachemire", 
                Category = catH, 
                Brand = brandPremium, 
                ProductType = typePull,
                Price = 899m,
                StockQuantity = 50,
                Description = "Pull luxueux en cachemire pur. Douceur exceptionnelle, coupe moderne. Un essentiel de votre garde-robe." 
            };
            var jeansSlim = new Product { 
                Name = "Jean Slim Indigo", 
                Category = catH, 
                Brand = brandUrban, 
                ProductType = typeJean,
                Price = 549m,
                StockQuantity = 50,
                Description = "Jean slim en denim stretch. Confort optimal, coupe moderne. Disponible en plusieurs tailles." 
            };
            var pantalonsChino = new Product { 
                Name = "Pantalon Chino Beige", 
                Category = catH, 
                Brand = brandClassic, 
                ProductType = typePantalon,
                Price = 399m,
                StockQuantity = 50,
                Description = "Chino classique en coton. Coupe droite, style intemporel. Parfait pour un look décontracté élégant." 
            };
            var vesteTexan = new Product { 
                Name = "Veste en Jean Brut", 
                Category = catH, 
                Brand = brandUrban, 
                ProductType = typeVeste,
                Price = 699m,
                StockQuantity = 50,
                Description = "Veste en denim brut. Style iconique, qualité premium. Un classique qui ne se démode jamais." 
            };
            var tshirtBasic = new Product { 
                Name = "T-Shirt Col Rond Basique", 
                Category = catH, 
                Brand = brandClassic, 
                ProductType = typeTshirt,
                Price = 149m,
                StockQuantity = 50,
                Description = "T-shirt essentiel en coton peigné. Coupe classique, confort absolu. Disponible en plusieurs couleurs." 
            };
            var blazerNavy = new Product { 
                Name = "Blazer Navy Non Structuré", 
                Category = catH, 
                Brand = brandPremium, 
                ProductType = typeBlazer,
                Price = 1299m,
                StockQuantity = 50,
                Description = "Blazer décontracté en laine. Coupe non structurée, style moderne. L'élégance sans effort." 
            };
            var sneakersBlanc = new Product { 
                Name = "Sneakers Minimalistes", 
                Category = catH, 
                Brand = brandUrban, 
                ProductType = typeChaussures,
                Price = 899m,
                StockQuantity = 50,
                Description = "Sneakers en cuir blanc. Design épuré, confort supérieur. La touche finale urbaine." 
            };
            var ceintureCuir = new Product { 
                Name = "Ceinture Cuir Marron", 
                Category = catH, 
                Brand = brandClassic, 
                ProductType = typeAccessoires,
                Price = 249m,
                StockQuantity = 50,
                Description = "Ceinture en cuir véritable. Boucle argentée, finition patinée. Indispensable." 
            };
            
            db.Products.AddRange(chemiseBlanche, chemisenoire, pullCachemire, jeansSlim, pantalonsChino, vesteTexan, tshirtBasic, blazerNavy, sneakersBlanc, ceintureCuir);
            await db.SaveChangesAsync();

            // Variantes
            db.ProductVariants.AddRange(
                // Chemise blanche
                new ProductVariant { ProductId = chemiseBlanche.Id, Size = "S", Color = "#FFFFFF", SKU = "COB-S-W", StockQuantity = 15 },
                new ProductVariant { ProductId = chemiseBlanche.Id, Size = "M", Color = "#FFFFFF", SKU = "COB-M-W", StockQuantity = 20 },
                new ProductVariant { ProductId = chemiseBlanche.Id, Size = "L", Color = "#FFFFFF", SKU = "COB-L-W", StockQuantity = 18 },
                new ProductVariant { ProductId = chemiseBlanche.Id, Size = "XL", Color = "#FFFFFF", SKU = "COB-XL-W", StockQuantity = 12 },
                
                // Chemise noire
                new ProductVariant { ProductId = chemisenoire.Id, Size = "S", Color = "#000000", SKU = "CNP-S-B", StockQuantity = 10 },
                new ProductVariant { ProductId = chemisenoire.Id, Size = "M", Color = "#000000", SKU = "CNP-M-B", StockQuantity = 15 },
                new ProductVariant { ProductId = chemisenoire.Id, Size = "L", Color = "#000000", SKU = "CNP-L-B", StockQuantity = 12 },
                
                // Pull cachemire
                new ProductVariant { ProductId = pullCachemire.Id, Size = "M", Color = "#2C3E50", SKU = "PCC-M-N", StockQuantity = 8 },
                new ProductVariant { ProductId = pullCachemire.Id, Size = "L", Color = "#2C3E50", SKU = "PCC-L-N", StockQuantity = 10 },
                new ProductVariant { ProductId = pullCachemire.Id, Size = "L", Color = "#95A5A6", SKU = "PCC-L-G", StockQuantity = 7 },
                
                // Jeans
                new ProductVariant { ProductId = jeansSlim.Id, Size = "30", Color = "#34495E", SKU = "JSI-30-I", StockQuantity = 12 },
                new ProductVariant { ProductId = jeansSlim.Id, Size = "32", Color = "#34495E", SKU = "JSI-32-I", StockQuantity = 15 },
                new ProductVariant { ProductId = jeansSlim.Id, Size = "34", Color = "#34495E", SKU = "JSI-34-I", StockQuantity = 10 },
                
                // Chino
                new ProductVariant { ProductId = pantalonsChino.Id, Size = "30", Color = "#D4A574", SKU = "PCB-30-B", StockQuantity = 14 },
                new ProductVariant { ProductId = pantalonsChino.Id, Size = "32", Color = "#D4A574", SKU = "PCB-32-B", StockQuantity = 18 },
                new ProductVariant { ProductId = pantalonsChino.Id, Size = "34", Color = "#D4A574", SKU = "PCB-34-B", StockQuantity = 12 },
                
                // T-shirt
                new ProductVariant { ProductId = tshirtBasic.Id, Size = "M", Color = "#FFFFFF", SKU = "TCB-M-W", StockQuantity = 25 },
                new ProductVariant { ProductId = tshirtBasic.Id, Size = "L", Color = "#FFFFFF", SKU = "TCB-L-W", StockQuantity = 20 },
                new ProductVariant { ProductId = tshirtBasic.Id, Size = "M", Color = "#000000", SKU = "TCB-M-B", StockQuantity = 30 },
                new ProductVariant { ProductId = tshirtBasic.Id, Size = "L", Color = "#000000", SKU = "TCB-L-B", StockQuantity = 22 },
                
                // Blazer
                new ProductVariant { ProductId = blazerNavy.Id, Size = "M", Color = "#1A1A2E", SKU = "BNN-M-N", StockQuantity = 6 },
                new ProductVariant { ProductId = blazerNavy.Id, Size = "L", Color = "#1A1A2E", SKU = "BNN-L-N", StockQuantity = 8 },
                
                // Sneakers
                new ProductVariant { ProductId = sneakersBlanc.Id, Size = "42", Color = "#FFFFFF", SKU = "SMB-42-W", StockQuantity = 10 },
                new ProductVariant { ProductId = sneakersBlanc.Id, Size = "43", Color = "#FFFFFF", SKU = "SMB-43-W", StockQuantity = 10 },
                
                // Ceinture
                new ProductVariant { ProductId = ceintureCuir.Id, Size = "90", Color = "#8B4513", SKU = "CCM-90-B", StockQuantity = 20 }
            );
            
            // Images de qualité (Unsplash)
            db.ProductImages.AddRange(
                // Chemise blanche
                new ProductImage { ProductId = chemiseBlanche.Id, Url = "https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                new ProductImage { ProductId = chemiseBlanche.Id, Url = "https://images.unsplash.com/photo-1596755094514-f87e34085b2c?q=80&w=800&auto=format&fit=crop", SortOrder = 2 },
                
                // Chemise noire
                new ProductImage { ProductId = chemisenoire.Id, Url = "https://images.unsplash.com/photo-1617127365659-c47fa864d8bc?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                
                // Pull
                new ProductImage { ProductId = pullCachemire.Id, Url = "https://images.unsplash.com/photo-1620799140188-3b2a02fd9a77?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                new ProductImage { ProductId = pullCachemire.Id, Url = "https://images.unsplash.com/photo-1620799139834-6b8f844fbe29?q=80&w=800&auto=format&fit=crop", SortOrder = 2 },
                
                // Jeans
                new ProductImage { ProductId = jeansSlim.Id, Url = "https://images.unsplash.com/photo-1624378439575-d8705ad7ae80?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                new ProductImage { ProductId = jeansSlim.Id, Url = "https://images.unsplash.com/photo-1542272604-787c3835535d?q=80&w=800&auto=format&fit=crop", SortOrder = 2 },
                
                // Chino
                new ProductImage { ProductId = pantalonsChino.Id, Url = "https://images.unsplash.com/photo-1473966968600-fa801b869a1a?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                
                // Veste jean
                new ProductImage { ProductId = vesteTexan.Id, Url = "https://images.unsplash.com/photo-1551028719-00167b16eac5?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                
                // T-shirt
                new ProductImage { ProductId = tshirtBasic.Id, Url = "https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                new ProductImage { ProductId = tshirtBasic.Id, Url = "https://images.unsplash.com/photo-1583743814966-8936f5b7be1a?q=80&w=800&auto=format&fit=crop", SortOrder = 2 },
                
                // Blazer
                new ProductImage { ProductId = blazerNavy.Id, Url = "https://images.unsplash.com/photo-1507679799987-c73779587ccf?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                new ProductImage { ProductId = blazerNavy.Id, Url = "https://images.unsplash.com/photo-1490114538077-0a7f8cb49891?q=80&w=800&auto=format&fit=crop", SortOrder = 2 },
                 
                // Sneakers
                new ProductImage { ProductId = sneakersBlanc.Id, Url = "https://images.unsplash.com/photo-1549298916-b41d501d3772?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                
                // Ceinture
                new ProductImage { ProductId = ceintureCuir.Id, Url = "https://images.unsplash.com/photo-1624222247344-550fb60583dc?q=80&w=800&auto=format&fit=crop", SortOrder = 1 }
            );
            await db.SaveChangesAsync();
        }

        // Seed admin user if configured
        var adminEmail = config["Admin:Email"];
        var adminPassword = config["Admin:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin is null)
            {
                admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                    await IdentitySeed.SeedRolesAsync(roleManager);
                    await userManager.AddToRoleAsync(admin, IdentitySeed.RoleAdmin);
                }
            }
        }

        // Incremental Seed for new types (Chaussures, Accessoires)
        // Check if types exist, if not, add them + products
        using var scope2 = services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        
        var existingTypes = await db2.ProductTypes.Select(t => t.Name).ToListAsync();
        if (!existingTypes.Contains("Chaussures") || !existingTypes.Contains("Accessoires") || !existingTypes.Contains("Pantalon") || !existingTypes.Contains("T-shirt"))
        {
            var catH = await db2.Categories.FirstOrDefaultAsync(c => c.Name == "Homme");
            var brandUrban = await db2.Brands.FirstOrDefaultAsync(b => b.Name == "Urban Chic") ?? new Brand { Name = "Urban Chic" };
            var brandClassic = await db2.Brands.FirstOrDefaultAsync(b => b.Name == "Classic Style") ?? new Brand { Name = "Classic Style" };

            if (catH != null)
            {
                var typesToAdd = new List<ProductType>();
                if (!existingTypes.Contains("Chaussures")) typesToAdd.Add(new ProductType { Name = "Chaussures", Slug = "chaussures" });
                if (!existingTypes.Contains("Accessoires")) typesToAdd.Add(new ProductType { Name = "Accessoires", Slug = "accessoires" });
                if (!existingTypes.Contains("Pantalon")) typesToAdd.Add(new ProductType { Name = "Pantalon", Slug = "pantalon" });
                if (!existingTypes.Contains("T-shirt")) typesToAdd.Add(new ProductType { Name = "T-shirt", Slug = "tshirt" });

                if (typesToAdd.Any())
                {
                    db2.ProductTypes.AddRange(typesToAdd);
                    await db2.SaveChangesAsync();
                }

                // Initial seed for Chaussures/Accessoires products (only if they were missing and we just added them via the logic above, 
                // but checking explicitly if they were missing from the START is safer to avoid dupes)
                if (!existingTypes.Contains("Chaussures"))
                {
                     var typeChaussures = await db2.ProductTypes.FirstOrDefaultAsync(t => t.Slug == "chaussures");
                     var typeAccessoires = await db2.ProductTypes.FirstOrDefaultAsync(t => t.Slug == "accessoires");
                     
                     if (typeChaussures != null && typeAccessoires != null) {
                        var sneakersBlanc = new Product
                        {
                            Name = "Sneakers Minimalistes",
                            Category = catH,
                            Brand = brandUrban,
                            ProductType = typeChaussures,
                            Price = 899m,
                            StockQuantity = 50,
                            Description = "Sneakers en cuir blanc. Design épuré."
                        };
                        var ceintureCuir = new Product
                        {
                            Name = "Ceinture Cuir Marron",
                            Category = catH,
                            Brand = brandClassic,
                            ProductType = typeAccessoires,
                            Price = 249m,
                            StockQuantity = 50,
                            Description = "Ceinture en cuir véritable."
                        };
                        db2.Products.AddRange(sneakersBlanc, ceintureCuir);
                        await db2.SaveChangesAsync();
                        
                        db2.ProductVariants.AddRange(
                            new ProductVariant { ProductId = sneakersBlanc.Id, Size = "42", Color = "#FFFFFF", SKU = "SMB-42-W", StockQuantity = 10 },
                            new ProductVariant { ProductId = ceintureCuir.Id, Size = "90", Color = "#8B4513", SKU = "CCM-90-B", StockQuantity = 20 }
                        );
                        db2.ProductImages.AddRange(
                            new ProductImage { ProductId = sneakersBlanc.Id, Url = "https://images.unsplash.com/photo-1549298916-b41d501d3772?q=80&w=800&auto=format&fit=crop", SortOrder = 1 },
                            new ProductImage { ProductId = ceintureCuir.Id, Url = "https://images.unsplash.com/photo-1624222247344-550fb60583dc?q=80&w=800&auto=format&fit=crop", SortOrder = 1 }
                        );
                        await db2.SaveChangesAsync();
                     }
                }
            }
        }
    }
}

