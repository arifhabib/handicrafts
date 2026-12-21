using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Market.Domain.Entities.Catalog;
using Market.Domain.Entities.Finance;
using Market.Domain.Entities.Sales;
using Market.Domain.Entities.Identity;

namespace Market.Infrastructure.Database.Seeders;

/// <summary>
/// Dynamic seeder koji se pokreće u runtime-u,
/// obično pri startu aplikacije (npr. u Program.cs).
/// Koristi se za unos demo/test podataka koji nisu dio migracije.
/// </summary>
public static class DynamicDataSeeder
{
    /// <summary>
    /// Demo kupci kojima pripadaju seed narudžbe.
    /// </summary>
    private static readonly string[] CustomerEmails =
    [
        "nina.bijedic@email.com",
        "iris.memic@email.com",
        "azra.smajic@email.com"
    ];

    public static async Task SeedAsync(DatabaseContext context)
    {
        // Šema baze se ne kreira ovdje: DatabaseInitializer prije seed-a pokreće migracije
        // (SQL Server) ili EnsureCreated (InMemory baza u testovima).

        await SeedProductCategoriesAsync(context);
        await SeedUsersAsync(context);
        await SeedProductsAsync(context);
        await SeedOrdersAsync(context);
        await SeedPromotionsAsync(context);
        await SeedPersonalizationTypesAsync(context);
        await SeedDesignTemplatesAsync(context);
        await SeedProductVariantsAsync(context);
        await LinkPersonalizedProductsAsync(context);
        await SeedExchangeRatesAsync(context);
    }

    /// <summary>
    /// Vrste personalizacije koje radnja nudi (cijene u KM, rok izrade u danima).
    /// </summary>
    private static async Task SeedPersonalizationTypesAsync(DatabaseContext context)
    {
        if (await context.PersonalizationTypes.AnyAsync())
            return;

        context.PersonalizationTypes.AddRange(
            new PersonalizationTypeEntity
            {
                Name = "Bakrorez",
                Description = "Bakrena povelja s vašim tekstom, slikom ili gotovim motivom.",
                PriceKm = 60.00m,
                ProductionDays = 5,
                AllowsText = true,
                AllowsImage = true,
                MaxTextLength = 40,
                MinImageWidthPx = 1000,
                IsEnabled = true
            },
            new PersonalizationTypeEntity
            {
                Name = "Štampa na majicu",
                Description = "Pamučna majica sa štampom vaše slike ili teksta.",
                PriceKm = 20.00m,
                ProductionDays = 3,
                AllowsText = true,
                AllowsImage = true,
                MaxTextLength = 60,
                MinImageWidthPx = 1000,
                IsEnabled = true
            },
            new PersonalizationTypeEntity
            {
                Name = "Štampa na šolju",
                Description = "Keramička šolja sa štampom vaše slike ili teksta.",
                PriceKm = 12.00m,
                ProductionDays = 2,
                AllowsText = true,
                AllowsImage = true,
                MaxTextLength = 30,
                MinImageWidthPx = 800,
                IsEnabled = true
            }
        );

        await context.SaveChangesAsync();
        Console.WriteLine("✅ Dynamic seed: personalization types added.");
    }

    /// <summary>
    /// Gotovi motivi za svaku vrstu personalizacije (vrste se traže po nazivu, ne po Id-u).
    /// </summary>
    private static async Task SeedDesignTemplatesAsync(DatabaseContext context)
    {
        if (await context.DesignTemplates.AnyAsync())
            return;

        var types = await context.PersonalizationTypes.ToDictionaryAsync(x => x.Name, x => x.Id);
        if (types.Count == 0)
            return;

        DesignTemplateEntity Template(string name, string imageUrl, string typeName) => new()
        {
            Name = name,
            ImageUrl = imageUrl,
            PersonalizationTypeId = types[typeName],
            IsEnabled = true
        };

        context.DesignTemplates.AddRange(
            Template("Stari most", "/images/motivi/stari-most.png", "Bakrorez"),
            Template("Kujundžiluk", "/images/motivi/kujundziluk.png", "Bakrorez"),
            Template("Mostarski ornament", "/images/motivi/ornament.png", "Bakrorez"),
            Template("Stari most – silueta", "/images/motivi/stari-most-silueta.png", "Štampa na majicu"),
            Template("Neretva", "/images/motivi/neretva.png", "Štampa na majicu"),
            Template("Mostarski ornament", "/images/motivi/ornament.png", "Štampa na šolju"),
            Template("Stari most – akvarel", "/images/motivi/stari-most-akvarel.png", "Štampa na šolju")
        );

        await context.SaveChangesAsync();
        Console.WriteLine("✅ Dynamic seed: design templates added.");
    }

    /// <summary>
    /// Varijante (veličina, boja, dimenzija) za proizvode koji ih imaju.
    /// Proizvodi se traže po nazivu; cijena i zaliha su po varijanti.
    /// </summary>
    private static async Task SeedProductVariantsAsync(DatabaseContext context)
    {
        if (await context.ProductVariants.AnyAsync())
            return;

        var products = await context.Products.ToDictionaryAsync(x => x.Name, x => x.Id);

        ProductVariantEntity Variant(string productName, string? size, string? color, string? dimension, decimal price, int stock) => new()
        {
            ProductId = products[productName],
            Size = size,
            Color = color,
            Dimension = dimension,
            Price = price,
            StockQuantity = stock,
            IsEnabled = true
        };

        var variants = new List<ProductVariantEntity>();

        // bakrorez u dimenzijama – veća povelja je skuplja
        if (products.ContainsKey("Bakrorez Stari most"))
            variants.AddRange(
            [
                Variant("Bakrorez Stari most", null, null, "20 x 30 cm", 40.00m, 10),
                Variant("Bakrorez Stari most", null, null, "30 x 40 cm", 55.00m, 6),
                Variant("Bakrorez Stari most", null, null, "40 x 60 cm", 80.00m, 3)
            ]);

        if (products.ContainsKey("Personalizovani bakrorez"))
            variants.AddRange(
            [
                Variant("Personalizovani bakrorez", null, null, "20 x 30 cm", 60.00m, 20),
                Variant("Personalizovani bakrorez", null, null, "30 x 40 cm", 75.00m, 15)
            ]);

        // majice u veličinama i bojama
        if (products.ContainsKey("Majica Mostar"))
            foreach (var size in new[] { "S", "M", "L", "XL" })
                variants.Add(Variant("Majica Mostar", size, "crna", null, 25.00m, 10));

        if (products.ContainsKey("Majica s vlastitim printom"))
            foreach (var color in new[] { "bijela", "crna" })
                foreach (var size in new[] { "S", "M", "L", "XL" })
                    variants.Add(Variant("Majica s vlastitim printom", size, color, null, 20.00m, 8));

        context.ProductVariants.AddRange(variants);
        await context.SaveChangesAsync();
        Console.WriteLine("✅ Dynamic seed: product variants added.");
    }

    /// <summary>
    /// Personalizovani proizvodi dobiju svoju vrstu personalizacije (proizvod → vrsta po nazivu).
    /// Radi samo dok nijedan proizvod nema vrstu – tako popuni i bazu napravljenu prije ove veze,
    /// a ne dira ono što je admin kasnije promijenio.
    /// </summary>
    private static async Task LinkPersonalizedProductsAsync(DatabaseContext context)
    {
        if (await context.Products.AnyAsync(x => x.PersonalizationTypeId != null))
            return;

        var types = await context.PersonalizationTypes.ToDictionaryAsync(x => x.Name, x => x.Id);
        var links = new Dictionary<string, string>
        {
            ["Personalizovani bakrorez"] = "Bakrorez",
            ["Majica s vlastitim printom"] = "Štampa na majicu",
            ["Šolja s vlastitim printom"] = "Štampa na šolju"
        };

        var products = await context.Products
            .Where(x => links.Keys.Contains(x.Name))
            .ToListAsync();

        foreach (var product in products)
        {
            if (types.TryGetValue(links[product.Name], out var typeId))
                product.PersonalizationTypeId = typeId;
        }

        if (products.Count > 0)
        {
            await context.SaveChangesAsync();
            Console.WriteLine("✅ Dynamic seed: personalized products linked to personalization types.");
        }
    }

    private static async Task SeedProductCategoriesAsync(DatabaseContext context)
    {
        if (!await context.ProductCategories.AnyAsync())
        {
            // Kategorije suvenirnice Handicrafts (Stari grad, Mostar)
            context.ProductCategories.AddRange(
                new ProductCategoryEntity
                {
                    Name = "Bakrorezi i bakrene slike",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Bakreni setovi",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Ručni rad",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Lampe",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Magneti",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Narukvice",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Standardni suveniri",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                },
                new ProductCategoryEntity
                {
                    Name = "Personalizacija",
                    IsEnabled = true,
                    CreatedAtUtc = DateTime.UtcNow
                }
            );
            await context.SaveChangesAsync();
            Console.WriteLine("✅ Dynamic seed: product categories added.");
        }
    }

    /// <summary>
    /// Kreira demo korisnike ako ih još nema u bazi.
    /// Uloge i IsEnabled se postavljaju eksplicitno (baza nema default vrijednosti za njih).
    /// </summary>
    private static async Task SeedUsersAsync(DatabaseContext context)
    {
        if (await context.Users.AnyAsync())
            return;

        var hasher = new PasswordHasher<MarketUserEntity>();

        var admin = new MarketUserEntity
        {
            Firstname = "Admin",
            Lastname = "Market",
            Email = "admin@market.local",
            PasswordHash = hasher.HashPassword(null!, "Admin123!"),
            Address = "Maršala Tita 1",
            City = "Sarajevo",
            IsAdmin = true,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var manager = new MarketUserEntity
        {
            Firstname = "Manager",
            Lastname = "Market",
            Email = "manager@market.local",
            PasswordHash = hasher.HashPassword(null!, "Manager123!"),
            Address = "Ferhadija 12",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = true,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var employee = new MarketUserEntity
        {
            Firstname = "Employee",
            Lastname = "Market",
            Email = "employee@market.local",
            PasswordHash = hasher.HashPassword(null!, "Employee123!"),
            Address = "Kralja Tvrtka 5",
            City = "Zenica",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var dummyForSwagger = new MarketUserEntity
        {
            Firstname = "Swagger",
            Lastname = "Demo",
            Email = "string",
            PasswordHash = hasher.HashPassword(null!, "string"),
            Address = "Zmaja od Bosne 8",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var dummyForTests = new MarketUserEntity
        {
            Firstname = "Test",
            Lastname = "User",
            Email = "test",
            PasswordHash = hasher.HashPassword(null!, "test123"),
            Address = "Titova 3",
            City = "Tuzla",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = true,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Demo customers for orders
        var customer1 = new MarketUserEntity
        {
            Firstname = "Nina",
            Lastname = "Bijedić",
            Email = "nina.bijedic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Bulevar Meše Selimovića 15",
            City = "Sarajevo",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-30)
        };

        var customer2 = new MarketUserEntity
        {
            Firstname = "Iris",
            Lastname = "Memić",
            Email = "iris.memic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Kneza Domagoja 22",
            City = "Mostar",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-25)
        };

        var customer3 = new MarketUserEntity
        {
            Firstname = "Azra",
            Lastname = "Smajić",
            Email = "azra.smajic@email.com",
            PasswordHash = hasher.HashPassword(null!, "Customer123!"),
            Address = "Trg slobode 4",
            City = "Tuzla",
            IsAdmin = false,
            IsManager = false,
            IsEmployee = false,
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-20)
        };

        context.Users.AddRange(
            admin,
            manager,
            employee,
            dummyForSwagger,
            dummyForTests,
            customer1,
            customer2,
            customer3
        );

        await context.SaveChangesAsync();
        Console.WriteLine("✅ Dynamic seed: demo users added.");
    }

    /// <summary>
    /// Kreira demo proizvode ako ih još nema u bazi.
    /// </summary>
    private static async Task SeedProductsAsync(DatabaseContext context)
    {
        if (await context.Products.AnyAsync())
            return;

        var categories = await context.ProductCategories
            .Where(c => c.IsEnabled)
            .ToDictionaryAsync(c => c.Name, c => c.Id);

        if (categories.Count == 0)
        {
            Console.WriteLine("⚠️  No categories found. Skipping product seed.");
            return;
        }

        // Pravi proizvod u kategoriji s datim nazivom; daysAgo određuje redoslijed "najnovijih" na početnoj.
        ProductEntity Product(string name, string description, decimal price, int stock, string category, int daysAgo) => new()
        {
            Name = name,
            Description = description,
            Price = price,
            StockQuantity = stock,
            CategoryId = categories[category],
            IsEnabled = true,
            CreatedAtUtc = DateTime.UtcNow.AddDays(-daysAgo)
        };

        // Cijene su u KM (bazna valuta)
        var products = new List<ProductEntity>
        {
            Product("Bakrorez Stari most", "Bakrena povelja s motivom Starog mosta, ručni rad iz Kujundžiluka.", 40.00m, 25, "Bakrorezi i bakrene slike", 19),
            Product("Bakrena slika Kujundžiluk 20 x 30 cm", "Bakrena slika s motivom čaršije, ručno kucana.", 35.00m, 12, "Bakrorezi i bakrene slike", 18),
            Product("Bakrena slika Stari most 40 x 60 cm", "Velika bakrena slika Starog mosta u drvenom ramu.", 120.00m, 4, "Bakrorezi i bakrene slike", 17),
            Product("Bakreni set za kafu", "Džezva, dva fildžana sa zarfovima, šećerluk i tacna.", 120.00m, 8, "Bakreni setovi", 16),
            Product("Bakrena džezva", "Ručno rađena bakrena džezva za dvije kafe.", 35.00m, 15, "Bakreni setovi", 15),
            Product("Keramička vaza Mostar", "Ručno oslikana keramička vaza s motivima Mostara.", 45.00m, 6, "Ručni rad", 14),
            Product("Drvena kutija Stari most", "Drvena kutija s graviranim motivom Starog mosta.", 30.00m, 10, "Ručni rad", 13),
            Product("Stakleni privjesak", "Privjesak od obojenog stakla, ručni rad.", 8.00m, 40, "Ručni rad", 12),
            Product("Bakrena orijentalna lampa", "Bakrena lampa s orijentalnim šarama, visina 30 cm.", 60.00m, 5, "Lampe", 11),
            Product("Mozaik lampa", "Stona lampa od staklenog mozaika.", 90.00m, 4, "Lampe", 10),
            Product("Magnet Stari most", "Magnet za frižider s motivom Starog mosta.", 6.00m, 120, "Magneti", 9),
            Product("Keramički magnet Mostar", "Ručno oslikan keramički magnet.", 7.00m, 80, "Magneti", 8),
            Product("Kožna narukvica s bakrenim detaljem", "Kožna narukvica s ugraviranim bakrenim motivom.", 15.00m, 30, "Narukvice", 7),
            Product("Šolja Stari most", "Keramička šolja s motivom Starog mosta, 330 ml.", 12.00m, 35, "Standardni suveniri", 6),
            Product("Majica Mostar", "Pamučna majica s natpisom Mostar.", 25.00m, 40, "Standardni suveniri", 5),
            Product("Privjesak za ključeve Stari most", "Metalni privjesak s motivom Starog mosta.", 5.00m, 100, "Standardni suveniri", 4),
            Product("Personalizovani bakrorez", "Bakrena povelja s vašim tekstom, slikom ili izabranim motivom.", 60.00m, 20, "Personalizacija", 3),
            Product("Majica s vlastitim printom", "Pamučna majica sa štampom vaše slike ili teksta.", 20.00m, 50, "Personalizacija", 2),
            Product("Šolja s vlastitim printom", "Keramička šolja sa štampom vaše slike ili teksta.", 12.00m, 50, "Personalizacija", 1)
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {products.Count} products added.");
    }

    /// <summary>
    /// Kreira demo narudžbe (orders) sa order items.
    /// </summary>
    private static async Task SeedOrdersAsync(DatabaseContext context)
    {
        if (await context.Orders.AnyAsync())
            return;

        // Učitaj demo kupce (ne admin/manager/employee naloge) i proizvode
        var customers = await context.Users
            .Where(u => CustomerEmails.Contains(u.Email))
            .ToListAsync();

        // Narudžbe ispod biraju proizvode po poziciji (Skip/Take), pa redoslijed mora biti stabilan
        var products = await context.Products
            .Where(p => p.IsEnabled)
            .OrderBy(p => p.Id)
            .ToListAsync();

        if (customers.Count < CustomerEmails.Length || products.Count < 12)
        {
            Console.WriteLine("⚠️  Demo customers or products not found. Skipping orders seed.");
            return;
        }

        var orders = new List<OrderEntity>();
        var orderCounter = 1;

        // Order 1 - Completed (customer1, 15 dana prije)
        var customer1 = customers.Single(c => c.Email == CustomerEmails[0]);
        var order1Date = DateTime.UtcNow.AddDays(-15);
        var order1Products = products.Take(3).ToList();

        var order1Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order1Products[0], 1, 0m), // proizvod 1
            CreateOrderItem(order1Products[1], 1, 10m), // proizvod 2 sa 10% popustom
            CreateOrderItem(order1Products[2], 2, 0m)  // 2 komada
        };

        var order1 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer1.Id,
            OrderedAtUtc = order1Date,
            PaidAtUtc = order1Date.AddHours(2),
            Status = OrderStatusType.Completed,
            TotalAmount = order1Items.Sum(i => i.Total),
            Note = "Brza dostava molim.",
            Items = order1Items,
            CreatedAtUtc = order1Date
        };

        orders.Add(order1);

        // Order 2 - Paid (customer2, 10 dana prije)
        var customer2 = customers.Single(c => c.Email == CustomerEmails[1]);
        var order2Date = DateTime.UtcNow.AddDays(-10);
        var order2Products = products.Skip(4).Take(2).ToList();

        var order2Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order2Products[0], 1, 5m), // sa 5% popustom
            CreateOrderItem(order2Products[1], 1, 0m)
        };

        var order2 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer2.Id,
            OrderedAtUtc = order2Date,
            PaidAtUtc = order2Date.AddMinutes(30),
            Status = OrderStatusType.Paid,
            TotalAmount = order2Items.Sum(i => i.Total),
            Note = null,
            Items = order2Items,
            CreatedAtUtc = order2Date
        };

        orders.Add(order2);

        // Order 3 - Confirmed (customer3, 5 dana prije)
        var customer3 = customers.Single(c => c.Email == CustomerEmails[2]);
        var order3Date = DateTime.UtcNow.AddDays(-5);
        var order3Products = products.Skip(8).Take(4).ToList();

        var order3Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order3Products[0], 1, 0m),
            CreateOrderItem(order3Products[1], 1, 0m),
            CreateOrderItem(order3Products[2], 2, 15m), // 2 komada sa 15% popustom
            CreateOrderItem(order3Products[3], 1, 0m)
        };

        var order3 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer3.Id,
            OrderedAtUtc = order3Date,
            PaidAtUtc = null,
            Status = OrderStatusType.Confirmed,
            TotalAmount = order3Items.Sum(i => i.Total),
            Note = "Kontaktirajte me prije dostave.",
            Items = order3Items,
            CreatedAtUtc = order3Date
        };

        orders.Add(order3);

        // Order 4 - Draft (customer1, 2 dana prije)
        var order4Date = DateTime.UtcNow.AddDays(-2);
        var order4Products = products.Skip(6).Take(2).ToList();

        var order4Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order4Products[0], 1, 0m),
            CreateOrderItem(order4Products[1], 3, 20m) // 3 komada sa 20% popustom
        };

        var order4 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer1.Id,
            OrderedAtUtc = order4Date,
            PaidAtUtc = null,
            Status = OrderStatusType.Draft,
            TotalAmount = order4Items.Sum(i => i.Total),
            Note = "Još razmišljam o boji...",
            Items = order4Items,
            CreatedAtUtc = order4Date
        };

        orders.Add(order4);

        // Order 5 - Cancelled (customer2, 7 dana prije)
        var order5Date = DateTime.UtcNow.AddDays(-7);
        var order5Products = products.Skip(3).Take(1).ToList();

        var order5Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order5Products[0], 1, 0m)
        };

        var order5 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer2.Id,
            OrderedAtUtc = order5Date,
            PaidAtUtc = null,
            Status = OrderStatusType.Cancelled,
            TotalAmount = order5Items.Sum(i => i.Total),
            Note = "Otkazan na zahtjev korisnika.",
            Items = order5Items,
            CreatedAtUtc = order5Date
        };

        orders.Add(order5);

        // Order 6 - Recent Paid (customer3, 1 dan prije)
        var order6Date = DateTime.UtcNow.AddDays(-1);
        var order6Products = products.Skip(10).Take(2).ToList();

        var order6Items = new List<OrderItemEntity>
        {
            CreateOrderItem(order6Products[0], 2, 0m),
            CreateOrderItem(order6Products[1], 1, 5m)
        };

        var order6 = new OrderEntity
        {
            ReferenceNumber = $"ORD-{orderCounter++:D4}",
            MarketUserId = customer3.Id,
            OrderedAtUtc = order6Date,
            PaidAtUtc = order6Date.AddHours(1),
            Status = OrderStatusType.Paid,
            TotalAmount = order6Items.Sum(i => i.Total),
            Note = "Express dostava.",
            Items = order6Items,
            CreatedAtUtc = order6Date
        };

        orders.Add(order6);

        context.Orders.AddRange(orders);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {orders.Count} orders added with {orders.Sum(o => o.Items.Count)} total items.");
    }

    /// <summary>
    /// Kreira demo promocije (baneri na početnoj stranici) ako ih još nema u bazi.
    /// </summary>
    private static async Task SeedPromotionsAsync(DatabaseContext context)
    {
        if (await context.Promotions.AnyAsync())
            return;

        var promotions = new List<PromotionEntity>
        {
            new PromotionEntity
            {
                Title = "Napravi svoj suvenir – tvoj tekst na bakrorezu",
                ImageUrl = "https://images.unsplash.com/photo-1607082348824-0a96f2a4b9da?w=800&h=300&fit=crop",
                TargetUrl = "/search",
                SortOrder = 1,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-30)
            },
            new PromotionEntity
            {
                Title = "Tvoja fotografija na šolji ili majici",
                ImageUrl = "https://images.unsplash.com/photo-1441986300917-64674bd600d8?w=800&h=300&fit=crop",
                TargetUrl = "/search",
                SortOrder = 2,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-25)
            },
            new PromotionEntity
            {
                Title = "Besplatna dostava za narudžbe preko 100 KM",
                ImageUrl = "https://images.unsplash.com/photo-1566576721346-d4a3b4eaeb55?w=800&h=300&fit=crop",
                TargetUrl = "/search",
                SortOrder = 3,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-20)
            },
            new PromotionEntity
            {
                Title = "Ručni rad iz Kujundžiluka – bakar i bakrorez",
                ImageUrl = "https://images.unsplash.com/photo-1556742393-d75f468bfcb0?w=800&h=300&fit=crop",
                TargetUrl = "/search",
                SortOrder = 4,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow.AddDays(-15)
            }
        };

        context.Promotions.AddRange(promotions);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {promotions.Count} promotions added.");
    }

    /// <summary>
    /// Približni kursevi za USD, CHF, GBP i RSD na četiri datuma u 2026, da konverzija radi odmah nakon pokretanja.
    /// Valute i fiksni kurs EUR (1,95583) dolaze iz migracije (StaticDataSeeder).
    /// Nisu stvarni kursevi: u produkciji ih unosi administrator ili se preuzimaju preko ExchangeRates:Provider.
    /// </summary>
    private static async Task SeedExchangeRatesAsync(DatabaseContext context)
    {
        const string source = "Seed (približno)";

        if (await context.ExchangeRates.AnyAsync(r => r.Source == source))
            return;

        // KM za 1 jedinicu valute, redom za 01.01, 01.04, 01.07. i 01.10.2026.
        var approximateRates = new Dictionary<string, decimal[]>
        {
            ["USD"] = [1.6650m, 1.6800m, 1.6600m, 1.6750m],
            ["CHF"] = [2.0900m, 2.1000m, 2.0850m, 2.0950m],
            ["GBP"] = [2.2400m, 2.2550m, 2.2300m, 2.2450m],
            ["RSD"] = [0.016690m, 0.016685m, 0.016692m, 0.016688m]
        };

        DateTime[] validFromDates =
        [
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
        ];

        var codes = approximateRates.Keys.ToList();
        var currencyIdsByCode = await context.Currencies
            .Where(c => codes.Contains(c.Code))
            .ToDictionaryAsync(c => c.Code, c => c.Id);

        var rates = new List<ExchangeRateEntity>();
        foreach (var (code, values) in approximateRates)
        {
            if (!currencyIdsByCode.TryGetValue(code, out var currencyId))
                continue;

            for (var i = 0; i < validFromDates.Length; i++)
            {
                rates.Add(new ExchangeRateEntity
                {
                    CurrencyId = currencyId,
                    RateToBase = values[i],
                    ValidFromUtc = validFromDates[i],
                    Source = source,
                    CreatedAtUtc = DateTime.UtcNow
                });
            }
        }

        context.ExchangeRates.AddRange(rates);
        await context.SaveChangesAsync();

        Console.WriteLine($"✅ Dynamic seed: {rates.Count} approximate exchange rates added.");
    }

    /// <summary>
    /// Helper metoda za kreiranje order itema sa kalkulacijama.
    /// </summary>
    private static OrderItemEntity CreateOrderItem(
        ProductEntity product,
        decimal quantity,
        decimal discountPercent)
    {
        var unitPrice = product.Price;
        var subtotal = quantity * unitPrice;
        var discountAmount = discountPercent > 0
            ? Math.Round(subtotal * (discountPercent / 100), 2)
            : 0m;
        var total = subtotal - discountAmount;

        return new OrderItemEntity
        {
            ProductId = product.Id,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Subtotal = subtotal,
            DiscountPercent = discountPercent > 0 ? discountPercent : null,
            DiscountAmount = discountAmount > 0 ? discountAmount : null,
            Total = total,
            Order = null, // EF sets the relationship when the item is added to OrderEntity.Items
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}