using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClothingStore.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClothingStore.Data;

public static class ProductAssetSeeder
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private static readonly Dictionary<string, string> ColorHexCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Black"] = "#111111",
        ["Blackboard"] = "#1F1F22",
        ["Blue"] = "#5D8FC9",
        ["Brown"] = "#6B4A32",
        ["Burnt Umber"] = "#7B3F27",
        ["Charcoal"] = "#3F4248",
        ["Cheery Sky"] = "#8EC7E8",
        ["Choco Toffee"] = "#8B5A3C",
        ["Coal Black"] = "#202124",
        ["Coconut Sugar"] = "#D8BFA5",
        ["Cornflower Sky"] = "#7AA7D9",
        ["Cream"] = "#F5EBDC",
        ["Dark Charcoal"] = "#2E3033",
        ["Dark Night"] = "#1D2430",
        ["Deep Blue Stripe"] = "#223C67",
        ["Deep Indigo"] = "#26395B",
        ["Dodger Blue"] = "#2F6EBD",
        ["Espresso Brown"] = "#4B3024",
        ["Forest Green"] = "#315B45",
        ["Frosty White"] = "#F5F6F2",
        ["Green"] = "#6F8F62",
        ["Indigo"] = "#293D6B",
        ["Ivory"] = "#F6F0E4",
        ["Ivory Mist"] = "#F4F1EA",
        ["Ivory Petal"] = "#F7EFE5",
        ["Latte Cream"] = "#D7BFA4",
        ["Locker Gray"] = "#8D8D8D",
        ["Matcha Latte"] = "#A7B787",
        ["Midnight Silence"] = "#20263A",
        ["Mocha Sky"] = "#B6A493",
        ["Muted Lilac"] = "#B8A8C6",
        ["Navy"] = "#16284A",
        ["Navy Ink"] = "#1C2C4F",
        ["Oat Milk"] = "#E8DCC8",
        ["Quite Deep Blue"] = "#1D3765",
        ["Roast Almond"] = "#B77C4D",
        ["Sand Beige"] = "#D6C6AD",
        ["Sandy Tan"] = "#C9A77B",
        ["Sky Blue"] = "#9DC7E4",
        ["Sky Mist"] = "#BFD7E8",
        ["Soft Cream"] = "#F3E8D5",
        ["Strawberry Milk"] = "#F0B8C5",
        ["Tan Brown"] = "#A2724F",
        ["Twilight Ink"] = "#27324E",
        ["Vanilla Yellow"] = "#ECD77A",
        ["Venetian Red"] = "#A83F35",
        ["Warm Chestnut"] = "#8A5738",
        ["Warm Umber"] = "#9A6240",
        ["White"] = "#F7F7F2",
        ["White Chalk"] = "#F2F0E9",
        ["White Millet"] = "#EFE8D6",
        ["Whipcream"] = "#FFF8EF"
    };

    private static readonly string[] DefaultSizeCodes = ["S", "M", "L", "XL"];
    private static readonly string[] SeedSizeCodes = ["One Size", "S", "M", "L", "XL"];

    public sealed record SeedResult(
        int ScannedCategories,
        int ScannedProducts,
        int ScannedVariantFolders,
        int ScannedImages,
        int AddedCategories,
        int AddedProducts,
        int AddedColors,
        int AddedSizes,
        int AddedVariants,
        int AddedImages,
        int CopiedImages);

    private sealed record ProductAsset(
        string CollectionName,
        string ProductName,
        string ColorName,
        IReadOnlyList<string> ImagePaths);

    public static async Task<SeedResult> SeedAsync(StoreDbContext dbContext, IWebHostEnvironment environment)
    {
        var sourceRoot = Path.Combine(environment.ContentRootPath, "assets", "uploaded-products", "Product");
        if (!Directory.Exists(sourceRoot))
        {
            return new SeedResult(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        var targetRoot = Path.Combine(environment.WebRootPath, "images", "products");
        Directory.CreateDirectory(targetRoot);

        var assets = DiscoverAssets(sourceRoot).ToList();
        var scannedCategories = assets.Select(x => x.CollectionName).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var scannedProducts = assets.Select(x => $"{x.CollectionName}/{x.ProductName}").Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var scannedVariantFolders = assets.Count;
        var scannedImages = assets.Sum(x => x.ImagePaths.Count);

        var categories = await dbContext.Categories.ToListAsync();
        var colors = await dbContext.Colors.ToListAsync();
        var sizes = await dbContext.Sizes.ToListAsync();
        var productBySlug = (await dbContext.Products.ToListAsync())
            .ToDictionary(x => x.Slug, StringComparer.OrdinalIgnoreCase);

        var addedCategories = 0;
        var addedProducts = 0;
        var addedColors = 0;
        var addedSizes = 0;
        var addedVariants = 0;
        var addedImages = 0;
        var copiedImages = 0;

        var sizeByCode = sizes.ToDictionary(x => x.SizeCode, StringComparer.OrdinalIgnoreCase);
        foreach (var sizeCode in SeedSizeCodes)
        {
            if (!sizeByCode.TryGetValue(sizeCode, out var size))
            {
                size = new Size
                {
                    SizeCode = sizeCode,
                    SortOrder = Array.IndexOf(SeedSizeCodes, sizeCode) + 1,
                    IsActive = true
                };
                dbContext.Sizes.Add(size);
                sizeByCode[sizeCode] = size;
                addedSizes++;
            }
            else if (!size.IsActive)
            {
                size.IsActive = true;
            }
        }

        var categoryByName = categories.ToDictionary(x => x.CategoryName, StringComparer.OrdinalIgnoreCase);
        var colorByName = colors.ToDictionary(x => x.ColorName, StringComparer.OrdinalIgnoreCase);

        foreach (var collectionGroup in assets.GroupBy(x => x.CollectionName, StringComparer.OrdinalIgnoreCase))
        {
            var collectionName = NormalizeCollectionName(collectionGroup.Key);
            if (!categoryByName.TryGetValue(collectionName, out var category))
            {
                category = new Category
                {
                    CategoryName = collectionName,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                dbContext.Categories.Add(category);
                categoryByName[collectionName] = category;
                addedCategories++;
            }
            else if (!category.IsActive || !string.Equals(category.CategoryName, collectionName, StringComparison.Ordinal))
            {
                category.IsActive = true;
                category.CategoryName = collectionName;
                category.UpdatedAt = DateTime.UtcNow;
            }

            await dbContext.SaveChangesAsync();

            foreach (var productGroup in collectionGroup.GroupBy(x => x.ProductName, StringComparer.OrdinalIgnoreCase))
            {
                var productName = productGroup.Key;
                var productSlug = Slugify(productName);

                var isNewProduct = !productBySlug.TryGetValue(productSlug, out var product);
                if (isNewProduct)
                {
                    product = new Product
                    {
                        ProductName = productName,
                        Slug = productSlug,
                        SearchNormalizedName = NormalizeSearchText(productName),
                        Description = $"Seeded from product image assets in {collectionName}.",
                        Gender = "Unisex",
                        Material = InferMaterial(productName),
                        FitType = InferFitType(productName),
                        CareInstructions = "Machine wash cold. Do not bleach. Tumble dry low.",
                        CategoryID = category.CategoryID,
                        IsActive = true,
                        IsBestSeller = false,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    dbContext.Products.Add(product);
                    await dbContext.SaveChangesAsync();

                    productBySlug[productSlug] = product;
                    addedProducts++;
                }
                else
                {
                    var updatedExistingProduct = false;
                    if (product!.CategoryID != category.CategoryID)
                    {
                        product.CategoryID = category.CategoryID;
                        updatedExistingProduct = true;
                    }

                    if (!product.IsActive)
                    {
                        product.IsActive = true;
                        updatedExistingProduct = true;
                    }

                    if (string.IsNullOrWhiteSpace(product.SearchNormalizedName))
                    {
                        product.SearchNormalizedName = NormalizeSearchText(product.ProductName);
                        updatedExistingProduct = true;
                    }

                    if (updatedExistingProduct)
                    {
                        product.UpdatedAt = DateTime.UtcNow;
                        await dbContext.SaveChangesAsync();
                    }
                }

                var price = InferPrice(productName);
                var productImageUrls = new List<string>();
                var productVariants = await dbContext.ProductVariants
                    .Include(v => v.Size)
                    .Include(v => v.Color)
                    .Include(v => v.ProductImages)
                    .Where(v => v.ProductID == product.ProductID)
                    .ToListAsync();

                foreach (var colorAsset in productGroup)
                {
                    var colorName = NormalizeColorName(colorAsset.ColorName);
                    if (!colorByName.TryGetValue(colorName, out var color))
                    {
                        color = new Color
                        {
                            ColorName = colorName,
                            HexCode = GuessHexCode(colorName),
                            IsActive = true
                        };
                        dbContext.Colors.Add(color);
                        await dbContext.SaveChangesAsync();
                        colorByName[colorName] = color;
                        addedColors++;
                    }
                    else if (!color.IsActive)
                    {
                        color.IsActive = true;
                    }

                    foreach (var size in DefaultSizeCodes.Select(code => sizeByCode[code]))
                    {
                        var variant = productVariants.FirstOrDefault(v => v.ColorID == color.ColorID && v.SizeID == size.SizeID);
                        if (variant is null)
                        {
                            variant = new ProductVariant
                            {
                                ProductID = product.ProductID,
                                ColorID = color.ColorID,
                                SizeID = size.SizeID,
                                Color = color,
                                Size = size,
                                SKU = MakeSku(product.ProductID, productSlug, colorName, size.SizeCode),
                                SellingPrice = price,
                                PhysicalStock = 50,
                                ReservedStock = 0,
                                WeightInGrams = InferWeightInGrams(productName),
                                IsActive = true,
                                CreatedAt = DateTime.UtcNow,
                                UpdatedAt = DateTime.UtcNow
                            };
                            dbContext.ProductVariants.Add(variant);
                            await dbContext.SaveChangesAsync();
                            productVariants.Add(variant);
                            addedVariants++;
                        }
                        else if (!variant.IsActive || variant.SellingPrice <= 0 || variant.PhysicalStock <= 0)
                        {
                            variant.IsActive = true;
                            if (variant.SellingPrice <= 0)
                            {
                                variant.SellingPrice = price;
                            }

                            if (variant.PhysicalStock <= 0)
                            {
                                variant.PhysicalStock = 50;
                            }

                            variant.UpdatedAt = DateTime.UtcNow;
                        }
                    }

                    var firstVariantForColor = productVariants
                        .Where(v => v.ColorID == color.ColorID)
                        .OrderBy(v => v.Size.SortOrder)
                        .ThenBy(v => v.Size.SizeCode)
                        .ThenBy(v => v.VariantID)
                        .FirstOrDefault();

                    if (firstVariantForColor is not null)
                    {
                        var displayOrder = 1;
                        var productImages = productVariants.SelectMany(v => v.ProductImages).ToList();
                        foreach (var sourcePath in colorAsset.ImagePaths.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
                        {
                            var copy = CopyImage(sourcePath, targetRoot, collectionName, productName, colorName);
                            if (copy.Copied)
                            {
                                copiedImages++;
                            }

                            if (productImages.Any(image => string.Equals(image.ImageURL, copy.Url, StringComparison.OrdinalIgnoreCase)))
                            {
                                productImageUrls.Add(copy.Url);
                                displayOrder++;
                                continue;
                            }

                            displayOrder = NextAvailableDisplayOrder(firstVariantForColor.ProductImages, displayOrder);
                            var productImage = new ProductImage
                            {
                                VariantID = firstVariantForColor.VariantID,
                                DisplayOrder = displayOrder,
                                ImageURL = copy.Url,
                                IsMain = displayOrder == 1
                            };
                            dbContext.ProductImages.Add(productImage);
                            firstVariantForColor.ProductImages.Add(productImage);
                            productImages.Add(productImage);

                            productImageUrls.Add(copy.Url);
                            displayOrder++;
                            addedImages++;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(product.ThumbnailUrl))
                {
                    product.ThumbnailUrl = productImageUrls.FirstOrDefault();
                }

                await dbContext.SaveChangesAsync();
            }
        }

        return new SeedResult(
            scannedCategories,
            scannedProducts,
            scannedVariantFolders,
            scannedImages,
            addedCategories,
            addedProducts,
            addedColors,
            addedSizes,
            addedVariants,
            addedImages,
            copiedImages);
    }

    private static IEnumerable<ProductAsset> DiscoverAssets(string sourceRoot)
    {
        foreach (var collectionDir in Directory.EnumerateDirectories(sourceRoot).OrderBy(Path.GetFileName))
        {
            var collectionName = Path.GetFileName(collectionDir);
            foreach (var productDir in Directory.EnumerateDirectories(collectionDir).OrderBy(Path.GetFileName))
            {
                var productName = Path.GetFileName(productDir);
                var directImages = GetImages(productDir).ToList();
                var variantDirs = Directory.EnumerateDirectories(productDir).OrderBy(Path.GetFileName).ToList();

                if (directImages.Count > 0 || variantDirs.Count == 0)
                {
                    yield return new ProductAsset(collectionName, productName, "Default", directImages);
                }

                foreach (var variantDir in variantDirs)
                {
                    var variantName = Path.GetFileName(variantDir);
                    var images = GetImages(variantDir).ToList();
                    if (images.Count == 0)
                    {
                        continue;
                    }

                    yield return new ProductAsset(
                        collectionName,
                        productName,
                        DeriveColorName(productName, variantName),
                        images);
                }
            }
        }
    }

    private static IEnumerable<string> GetImages(string directory)
    {
        return Directory
            .EnumerateFiles(directory)
            .Where(path => ImageExtensions.Contains(Path.GetExtension(path)))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
    }

    private static string DeriveColorName(string productName, string variantName)
    {
        var colorName = variantName.Trim();
        if (colorName.StartsWith(productName, StringComparison.OrdinalIgnoreCase))
        {
            colorName = colorName[productName.Length..].Trim(' ', '-', '_');
        }

        var knownColor = ColorHexCodes.Keys
            .OrderByDescending(x => x.Length)
            .FirstOrDefault(color =>
                colorName.EndsWith(color, StringComparison.OrdinalIgnoreCase) ||
                colorName.Contains($" {color}", StringComparison.OrdinalIgnoreCase));

        return string.IsNullOrWhiteSpace(knownColor)
            ? (string.IsNullOrWhiteSpace(colorName) ? "Default" : colorName)
            : knownColor;
    }

    private static string NormalizeColorName(string colorName)
    {
        var normalized = Regex.Replace(colorName.Trim(), @"\s+", " ");
        return string.IsNullOrWhiteSpace(normalized) ? "Default" : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(normalized.ToLowerInvariant());
    }

    private static string NormalizeCollectionName(string collectionName)
    {
        var normalized = Regex.Replace(collectionName.Trim(), @"\s+", " ");
        return normalized.Equals("Always in Office", StringComparison.OrdinalIgnoreCase)
            ? "Always In Office"
            : normalized;
    }

    private static decimal InferPrice(string productName)
    {
        var name = productName.ToLowerInvariant();

        if (ContainsAny(name, "jacket", "blazer", "outerwear", "windbreaker")) return 899000m;
        if (ContainsAny(name, "jeans", "denim")) return 799000m;
        if (ContainsAny(name, "pants", "trousers", "capri", "cargo")) return 699000m;
        if (ContainsAny(name, "hoodie", "sweater", "cardigan", "sweat")) return 699000m;
        if (ContainsAny(name, "shirt", "sơ mi", "so mi")) return 499000m;
        if (ContainsAny(name, "polo")) return 449000m;
        if (ContainsAny(name, "short")) return 449000m;
        if (ContainsAny(name, "skirt", "dress")) return 699000m;
        if (ContainsAny(name, "lanyard", "tie", "cap", "bag", "purse", "sticker", "scarf", "mirror", "griptok", "socks", "backpack", "blanket")) return 199000m;
        if (ContainsAny(name, "t-shirt", "tee", "tshirt", "tank", "jersey", "boxer")) return 399000m;

        return 399000m;
    }

    private static bool ContainsAny(string value, params string[] terms)
    {
        return terms.Any(value.Contains);
    }

    private static int NextAvailableDisplayOrder(IEnumerable<ProductImage> images, int requestedOrder)
    {
        var order = Math.Max(1, requestedOrder);
        var usedOrders = images.Select(x => x.DisplayOrder).ToHashSet();
        while (usedOrders.Contains(order))
        {
            order++;
        }

        return order;
    }

    private static string InferMaterial(string productName)
    {
        var name = productName.ToLowerInvariant();
        if (ContainsAny(name, "denim", "jeans")) return "Denim";
        if (ContainsAny(name, "purse", "bag", "backpack")) return "Canvas";
        if (ContainsAny(name, "jacket", "windbreaker")) return "Polyester Blend";
        return "Cotton Blend";
    }

    private static string InferFitType(string productName)
    {
        var name = productName.ToLowerInvariant();
        if (ContainsAny(name, "oversized", "relaxed")) return "Relaxed";
        if (ContainsAny(name, "baby tee", "mini dress", "tank")) return "Slim";
        return "Regular";
    }

    private static int InferWeightInGrams(string productName)
    {
        var name = productName.ToLowerInvariant();
        if (ContainsAny(name, "jacket", "blazer", "hoodie", "sweater", "cardigan")) return 700;
        if (ContainsAny(name, "pants", "trousers", "jeans", "denim")) return 600;
        if (ContainsAny(name, "bag", "backpack")) return 500;
        if (ContainsAny(name, "cap", "tie", "lanyard", "sticker", "mirror", "griptok", "socks")) return 150;
        return 300;
    }

    private static string GuessHexCode(string colorName)
    {
        foreach (var entry in ColorHexCodes.OrderByDescending(x => x.Key.Length))
        {
            if (colorName.Contains(entry.Key, StringComparison.OrdinalIgnoreCase))
            {
                return entry.Value;
            }
        }

        return colorName.Equals("Default", StringComparison.OrdinalIgnoreCase) ? "#D8D2C4" : "#999999";
    }

    private static (string Url, bool Copied) CopyImage(
        string sourcePath,
        string targetRoot,
        string collectionName,
        string productName,
        string colorName)
    {
        var relativeDir = Path.Combine(Slugify(collectionName), Slugify(productName), Slugify(colorName));
        var targetDir = Path.Combine(targetRoot, relativeDir);
        Directory.CreateDirectory(targetDir);

        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        var baseName = Slugify(Path.GetFileNameWithoutExtension(sourcePath));
        var fileName = $"{baseName}{extension}";
        var targetPath = Path.Combine(targetDir, fileName);

        var suffix = 2;
        while (File.Exists(targetPath) && new FileInfo(targetPath).Length != new FileInfo(sourcePath).Length)
        {
            fileName = $"{baseName}-{suffix++}{extension}";
            targetPath = Path.Combine(targetDir, fileName);
        }

        var copied = false;
        if (!File.Exists(targetPath))
        {
            File.Copy(sourcePath, targetPath);
            copied = true;
        }

        var url = "/images/products/" + string.Join('/',
            relativeDir.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Append(fileName));

        return (url, copied);
    }

    private static string MakeSku(int productId, string productSlug, string colorName, string sizeCode)
    {
        var productPart = Slugify(productSlug).Replace("-", "").ToUpperInvariant();
        var colorPart = Slugify(colorName).Replace("-", "").ToUpperInvariant();
        if (productPart.Length > 16) productPart = productPart[..16];
        if (colorPart.Length > 10) colorPart = colorPart[..10];

        return $"WW-{productId}-{productPart}-{colorPart}-{sizeCode}".TrimEnd('-');
    }

    private static string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Guid.NewGuid().ToString("N")[..12];
        }

        var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.IsLetterOrDigit(character) ? character : '-');
        }

        var slug = Regex.Replace(builder.ToString(), "-+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? Guid.NewGuid().ToString("N")[..12] : slug;
    }

    private static string NormalizeSearchText(string value)
    {
        var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return Regex.Replace(builder.ToString(), @"\s+", " ");
    }
}
