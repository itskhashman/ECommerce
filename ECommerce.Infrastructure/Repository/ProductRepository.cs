

using ECommerce.Application.Interface.Repository;
using ECommerce.Domain.Entities.Products;
using ECommerce.Domain.Entities.Products.Lookups;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repository
{
    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<int?> GetTotalProductsAsync()
        {
            return await _context.Products.Where(p => !p.IsDeleted).CountAsync();
        }
        public async Task<Product?> GetProductWithGraphByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantOptions)
                .Include(p => p.Skus)
                    .ThenInclude(s => s.SKUJoinOptions)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Product> UpdateProductAsync(Product product)
        {
            var existing = await _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantOptions)
                .Include(p => p.Skus)
                    .ThenInclude(s => s.SKUJoinOptions)
                .FirstOrDefaultAsync(p => p.Id == product.Id)
                ?? throw new Exception($"Product {product.Id} not found");

            existing.NameEn = product.NameEn;
            existing.NameAr = product.NameAr;
            existing.DescriptionEn = product.DescriptionEn;
            existing.DescriptionAr = product.DescriptionAr;
            existing.IsActive = product.IsActive;
            existing.CategoryId = product.CategoryId;
            existing.DiscountTypeId = product.DiscountTypeId;
            existing.DiscountAmount = product.DiscountAmount;
            existing.HasNestedVariants = product.HasNestedVariants;

            var incomingUrls = product.ProductImages.Select(i => i.URL).ToHashSet();
            var removedImages = existing.ProductImages.Where(i => !incomingUrls.Contains(i.URL)).ToList();

            if (removedImages.Any())
            {
                _context.ProductImages.RemoveRange(removedImages);
            }

            foreach (var img in product.ProductImages)
            {
                var existingImg = existing.ProductImages.FirstOrDefault(i => i.URL == img.URL);

                if (existingImg == null)
                {
                    existing.ProductImages.Add(new ProductImage
                    {
                        ProductId = existing.Id,
                        URL = img.URL,
                        IsMain = img.IsMain,
                        AltText = img.AltText,
                        SortOrder = img.SortOrder,
                        CreatedAt = img.CreatedAt != default ? img.CreatedAt : DateTime.UtcNow
                    });
                }
                else
                {
                    if (existingImg.IsMain != img.IsMain ||
                        existingImg.AltText != img.AltText ||
                        existingImg.SortOrder != img.SortOrder)
                    {
                        existingImg.IsMain = img.IsMain;
                        existingImg.AltText = img.AltText;
                        existingImg.SortOrder = img.SortOrder;
                    }
                }
            }

            async Task DeleteOptionAndSkus(int optionId)
            {
                var joinRecords = await _context.SKUProductVariantOptions
                    .Where(jo => jo.ProductVariantOptionsId == optionId)
                    .ToListAsync();

                if (joinRecords.Any())
                {
                    var skuIds = joinRecords.Select(jo => jo.SkuId).Distinct().ToList();

                    var allJoinsForSkus = await _context.SKUProductVariantOptions
                        .Where(jo => skuIds.Contains(jo.SkuId))
                        .ToListAsync();

                    if (allJoinsForSkus.Any())
                        _context.SKUProductVariantOptions.RemoveRange(allJoinsForSkus);

                    var skusToDelete = await _context.Skus
                        .Where(s => skuIds.Contains(s.Id))
                        .ToListAsync();

                    if (skusToDelete.Any())
                        _context.Skus.RemoveRange(skusToDelete);
                }

                var opt = await _context.ProductVariantOptions.FindAsync(optionId);
                if (opt != null)
                    _context.ProductVariantOptions.Remove(opt);

                if (_context.ChangeTracker.HasChanges())
                    await _context.SaveChangesAsync();
            }

            var incomingVariantIds = product.ProductVariants
                .Where(v => v.Id > 0).Select(v => v.Id).ToHashSet();

            foreach (var removedVariant in existing.ProductVariants
                .Where(v => !incomingVariantIds.Contains(v.Id)).ToList())
            {
                foreach (var opt in removedVariant.ProductVariantOptions.ToList())
                    await DeleteOptionAndSkus(opt.Id);

                _context.ProductVariants.Remove(removedVariant);
                await _context.SaveChangesAsync();
            }

            existing = await _context.Products
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantOptions)
                .Include(p => p.Skus)
                    .ThenInclude(s => s.SKUJoinOptions)
                .FirstAsync(p => p.Id == product.Id);

            var newOptionMap = new Dictionary<ProductVariantOptions, ProductVariantOptions>();

            foreach (var incomingVariant in product.ProductVariants.ToList())
            {
                ProductVariant variantEntity;

                if (incomingVariant.Id > 0)
                {
                    variantEntity = existing.ProductVariants.FirstOrDefault(v => v.Id == incomingVariant.Id);
                    if (variantEntity == null) continue;

                    if (variantEntity.NameEn != incomingVariant.NameEn ||
                        variantEntity.NameAr != incomingVariant.NameAr ||
                        variantEntity.IsMainVariant != incomingVariant.IsMainVariant)
                    {
                        variantEntity.NameEn = incomingVariant.NameEn;
                        variantEntity.NameAr = incomingVariant.NameAr;
                        variantEntity.IsMainVariant = incomingVariant.IsMainVariant;
                        await _context.SaveChangesAsync();
                    }
                }
                else
                {
                    variantEntity = new ProductVariant
                    {
                        ProductId = existing.Id,
                        NameEn = incomingVariant.NameEn,
                        NameAr = incomingVariant.NameAr,
                        IsMainVariant = incomingVariant.IsMainVariant,
                        ProductVariantOptions = new List<ProductVariantOptions>()
                    };
                    _context.ProductVariants.Add(variantEntity);
                    await _context.SaveChangesAsync();

                    existing.ProductVariants.Add(variantEntity);
                }

                var incomingOptionIds = incomingVariant.ProductVariantOptions
                    .Where(o => o.Id > 0).Select(o => o.Id).ToHashSet();

                foreach (var removedOpt in variantEntity.ProductVariantOptions
                    .Where(o =>!incomingOptionIds.Contains(o.Id)).ToList())
                {
                    await DeleteOptionAndSkus(removedOpt.Id);
                    variantEntity.ProductVariantOptions.Remove(removedOpt);
                }

                foreach (var incomingOpt in incomingVariant.ProductVariantOptions.ToList())
                {
                    if (incomingOpt.Id > 0)
                    {
                        var optionEntity = variantEntity.ProductVariantOptions
                            .FirstOrDefault(o => o.Id == incomingOpt.Id);

                        if (optionEntity == null) continue;

                        if (optionEntity.NameEn != incomingOpt.NameEn ||
                            optionEntity.NameAr != incomingOpt.NameAr)
                        {
                            optionEntity.NameEn = incomingOpt.NameEn;
                            optionEntity.NameAr = incomingOpt.NameAr;
                            await _context.SaveChangesAsync();
                        }
                    }
                    else
                    {
                       var newOption = new ProductVariantOptions
                        {
                            NameEn = incomingOpt.NameEn,
                            NameAr = incomingOpt.NameAr
                        };

                        variantEntity.ProductVariantOptions.Add(newOption);

                        newOptionMap[incomingOpt] = newOption;
                    }
                }

                await _context.SaveChangesAsync();
            }

            existing = await _context.Products
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantOptions)
                .Include(p => p.Skus)
                    .ThenInclude(s => s.SKUJoinOptions)
                .FirstAsync(p => p.Id == product.Id);

            foreach (var incomingSku in product.Skus)
            {
                var resolvedOptIds = new List<int>();

                foreach (var jo in incomingSku.SKUJoinOptions)
                {
                    if (jo.ProductVariantOptionsId > 0)
                    {
                        resolvedOptIds.Add(jo.ProductVariantOptionsId);
                    }
                    else if (jo.ProductVariantOptions != null)
                    {
                        if (newOptionMap.TryGetValue(jo.ProductVariantOptions, out var savedOpt))
                        {
                            resolvedOptIds.Add(savedOpt.Id);
                        }
                        else
                        {
                            var fallback = existing.ProductVariants
                                .SelectMany(v => v.ProductVariantOptions)
                                .FirstOrDefault(o => o.NameEn == jo.ProductVariantOptions.NameEn
                                                 && o.NameAr == jo.ProductVariantOptions.NameAr);
                            if (fallback != null) resolvedOptIds.Add(fallback.Id);
                        }
                    }
                }

                if (resolvedOptIds.Count == 0) continue;

                var matchedSku = existing.Skus.FirstOrDefault(s =>
                    s.SKUJoinOptions.Count == resolvedOptIds.Count &&
                    resolvedOptIds.All(id => s.SKUJoinOptions.Any(jo => jo.ProductVariantOptionsId == id)));

                if (matchedSku != null)
                {
                    matchedSku.Price = incomingSku.Price;
                    matchedSku.Stock = incomingSku.Stock;
                    matchedSku.SkuCode = incomingSku.SkuCode;
                    matchedSku.IsActive = incomingSku.IsActive;
                }
                else
                {
                    _context.Skus.Add(new Sku
                    {
                        ProductId = existing.Id,
                        SkuCode = incomingSku.SkuCode,
                        Price = incomingSku.Price,
                        Stock = incomingSku.Stock,
                        IsActive = incomingSku.IsActive,
                        SKUJoinOptions = resolvedOptIds.Select(optId => new SKUProductVariantOptions
                        {
                            ProductVariantOptionsId = optId
                        }).ToList()
                    });
                }

                if (_context.ChangeTracker.HasChanges())
                    await _context.SaveChangesAsync();
            }

            if (_context.ChangeTracker.HasChanges())
                await _context.SaveChangesAsync();

            return await _context.Products
                .Include(p => p.ProductImages)
                .Include(p => p.ProductVariants)
                    .ThenInclude(v => v.ProductVariantOptions)
                .Include(p => p.Skus)
                    .ThenInclude(s => s.SKUJoinOptions)
                .FirstAsync(p => p.Id == existing.Id);
        }
        public async Task<Dictionary<int, Product>> GetTopProductsAsync()
        {
            var topProductsData = await _context.OrderItems
                .Where(oi => !oi.IsDeleted)
                .GroupBy(oi => oi.Sku.ProductId)
                .OrderByDescending(group => group.Sum(oi => oi.Quantity))
                .Take(5)
                .Select(group => new
                {
                    TotalSold = group.Sum(oi => oi.Quantity),
                    Product = group.Select(oi => oi.Sku.Product).FirstOrDefault()
                })
                .ToListAsync();

            return topProductsData
                .Where(x => x.Product != null)
                .ToDictionary(
                    x => x.TotalSold,
                    x => x.Product!
                );
        }
        public async Task<IEnumerable<Product>?> GetNewestProductsAsync()
        {
            var products = await _context.Products
                .Where(p => !p.IsDeleted && p.IsActive)
                .Include(p => p.ProductVariants)
                .Include(p => p.DiscountType)
                .Include(p => p.ProductImages)
                .OrderBy(p => p.CreatedAt)
                .Take(10)
                .ToListAsync();

            return products;
        }

        public async Task<IEnumerable<Product>?> GetProductsByCategoryIdAsync(int categoryId)
        {
            var Products = await _context.Products
                .AsNoTracking()
                .Where(p => p.CategoryId == categoryId && !p.IsDeleted && p.IsActive)
                .ToListAsync();
            return Products;
        }
        public async Task<Product?> GetProductBySkuId(int skuId)
        {
            return await _context.Products
                .AsNoTracking()
                .Include(p => p.Skus.Where(s => !s.IsDeleted && s.Id == skuId))
                .FirstOrDefaultAsync(p => p.Skus.Any(s => s.Id == skuId) && !p.IsDeleted);
        }
        public async Task<Product?> GetAllProductDetailsAsync(int productId)
        {
            return await _context.Products
                    .AsNoTracking()
                    .AsSplitQuery()
                    .Include(p => p.Category)
                    .Include(p => p.DiscountType)
                    .Include(p => p.ProductImages.Where(pi => !pi.IsDeleted))
                    .Include(p => p.ProductVariants.Where(pv => !pv.IsDeleted))
                        .ThenInclude(pv => pv.ProductVariantOptions.Where(pvo => !pvo.IsDeleted))
                    .Include(p => p.Skus.Where(s => !s.IsDeleted))
                        .ThenInclude(s => s.SKUJoinOptions)
                            .ThenInclude(jo => jo.ProductVariantOptions)
                                .ThenInclude(pvo => pvo.ProductVariant)
                    .FirstOrDefaultAsync(p => p.Id == productId && !p.IsDeleted);
        }

        public async Task<IEnumerable<Product>?> GetAllProductsWithMainImageAsync()
        {
            var productsList = await _context.Products
                .Where(p => !p.IsDeleted)
                .Include(p => p.ProductImages.Where(pi => !pi.IsDeleted && pi.IsMain))
                .ToListAsync();

            return productsList;
        }
        public async Task<IEnumerable<Product>?> GetMostReviewedProductsAsync() // needs update
        {
            var products = await _context.Products
                .Where(p => !p.IsDeleted && p.IsActive)
                .ToListAsync();
            return products;
        }

        public async Task<IEnumerable<DiscountType>?> GetDiscountTypesAsync()
        {
            var discountTypes = await _context.DiscountTypes
                .Where(dt => !dt.IsDeleted)
                .ToListAsync();
            return discountTypes;
        }

        public async Task<IEnumerable<Product>?> GetProductsByNameAsync(string name, int? categoryId, decimal? minPrice, decimal? maxPrice, bool inStockOnly = false)
        {
            var products = await _context.Products
                .Where(p => !p.IsDeleted && p.IsActive && EF.Functions.Like(p.NameEn, $"%{name}%"))
                .Include(p => p.ProductImages.Where(pi => !pi.IsDeleted && pi.IsMain))
                .Include(p => p.Skus.Where(s => !s.IsDeleted && s.Stock > 0))
                .ToListAsync();

            if (minPrice.HasValue)
            {
                products = products.Where(p => p.Skus.Any(s => s.Price >= minPrice.Value)).ToList();
            }

            if (maxPrice.HasValue)
            {
                products = products.Where(p => p.Skus.Any(s => s.Price <= maxPrice.Value)).ToList();
            }
            if (inStockOnly)
            {
                products = products.Where(p => p.Skus.Any(s => s.Stock > 0)).ToList();
            }
            if (categoryId.HasValue)
            {
                products = await _context.Products
                    .Where(p => p.Category.ParentCategoryId == categoryId.Value && !p.IsDeleted && p.IsActive && EF.Functions.Like(p.NameEn, $"%{name}%"))
                    .Include(p => p.ProductImages.Where(pi => !pi.IsDeleted && pi.IsMain))
                    .Include(p => p.Skus.Where(s => !s.IsDeleted))
                    .ToListAsync();
            }
            return products;
        }
        public async Task UpdateProductStockAsync(int skuId, int quantity)
        {
            var skusToUpdate = await _context.Skus
                .Where(s => s.Id == skuId)
                .FirstOrDefaultAsync();

            skusToUpdate.Stock -= quantity;

            await _context.SaveChangesAsync();
        }
    }
}