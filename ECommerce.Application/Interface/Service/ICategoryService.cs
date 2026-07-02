using ECommerce.Application.DTOs.Category;

namespace ECommerce.Application.Interfaces.services
{
    public interface ICategoryService
    {
        public Task<IEnumerable<CategoryDto>?> GetTopCategoriesAsync();
        public Task<int?> GetTotalCategoriesAsync();
        public Task<IEnumerable<CategoryDto>?> GetAllAsync();
        public Task<IEnumerable<CategoryDto>?> GetAllOrderedAsync();
        public Task<IEnumerable<CategoryDto>?> GetAllMainCategoriesAsync(bool? onlyActive = null);
        public Task<IEnumerable<CategoryDto>?> GetAllSubCategoriesAsync();
        public Task<IEnumerable<CategoryDto>?> GetSubCategoriesByMainCategoryIdAsync(int mainCategoryId);
        public Task<CategoryDto?> GetByIdAsync(int id);
        public Task<CategoryDto> CreateAsync(CreateCategoryDto dto);
        public Task<CategoryDto> UpdateAsync(UpdateCategoryDto dto);
        public Task DeleteAsync(int id);
    }
}