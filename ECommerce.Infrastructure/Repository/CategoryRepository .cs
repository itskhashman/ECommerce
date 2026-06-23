using ECommerce.Application.Interface.Repository;
using ECommerce.Domain.Entities.Products;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repository
{
    public class CategoryRepository : GenericRepository<Category>, ICategoryRepository
    {
        public CategoryRepository(ApplicationDbContext context) : base(context)
        {
        }
        public async Task<IEnumerable<Category>?> GetAllAsync()
        {
            return await _context.Categories
                .IgnoreQueryFilters()
                .Where(c => !c.IsDeleted)
                .ToListAsync();
        }
        public async Task<Category?> GetByIDAsync(int id)
        {
            return await _context.Categories
                .IgnoreQueryFilters()
                .Where(c => !c.IsDeleted && c.Id == id)
                .FirstOrDefaultAsync();
        }
        public async Task<Dictionary<int, Category>> GetTopCategoriesAsync()
        {
            var topCategoriesData = await _context.OrderItems
                .GroupBy(oi => oi.Sku.Product.CategoryId)
                .OrderByDescending(group => group.Sum(oi => oi.Quantity))
                .Take(5)
                .Select(group => new
                {
                    TotalSold = group.Sum(oi => oi.Quantity),
                    Category = group.Select(oi => oi.Sku.Product.Category).FirstOrDefault()
                })
                .ToListAsync();

            return topCategoriesData
                .Where(x => x.Category != null)
                .ToDictionary(
                    x => x.TotalSold,
                    x => x.Category!
                );
        }
        public async Task<int> GetTotalCategoriesAsync()
        {
            return await _context.Categories
                .CountAsync();
        }
        public async Task<IEnumerable<Category>> GetMainCategoriesAsync(bool? onlyActive = null)
        {
            var query = _context.Categories
                .IgnoreQueryFilters()
                .Where(c => c.ParentCategoryId == null && !c.IsDeleted);

            if (onlyActive.HasValue && onlyActive.Value)
            {
                query = query.Where(c => c.IsActive);
            }

            return await query.ToListAsync();
        }

        public async Task<IEnumerable<Category>> GetSubCategoriesAsync()
        {
            return await _context.Categories
                .IgnoreQueryFilters()
                .Where(c => c.ParentCategoryId != null && !c.IsDeleted)
                .ToListAsync();
        }

        public async Task<IEnumerable<Category>> GetSubCategoriesByMainCategoryIdAsync(int mainCategoryId)
        {
            return await _context.Categories
                .Where(c => c.ParentCategoryId == mainCategoryId)
                .ToListAsync();
        }
        public async Task<bool> ExistsByNameAsync(string nameEn, string nameAr, int? excludeId = null)
        {
            return await _context.Categories
                .AnyAsync(c => (!excludeId.HasValue || c.Id != excludeId.Value) &&
                               (c.NameEn.ToLower() == nameEn.ToLower() ||
                                c.NameAr == nameAr));
        }

    }
}