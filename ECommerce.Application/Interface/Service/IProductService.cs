using ECommerce.Application.DTOs.Lookups;
using ECommerce.Application.DTOs.Products;

namespace ECommerce.Application.Interfaces.services
{
    public interface IProductService
    {
        public Task<int?> GetTotalProductsAsync();
        public Task<IEnumerable<ProductDto>?> GetTopProductsAsync();
        public Task<IEnumerable<ProductDto>?> GetNewestProductsAsync();
        public Task<IEnumerable<ProductDto>> GetAllByCategoryIdAsync(int categoryId);
        public Task<IEnumerable<ProductDto>> GetAllProductsWithMainImageAsync();
        public Task<IEnumerable<DiscountTypeDto>> GetDiscountTypesAsync();
        public Task<IEnumerable<ProductDto>> GetAllAsync();
        public Task<ProductDto?> GetProductByIdAsync(int id);
        public Task<IEnumerable<ProductDto>> GetProductsByNameAsync(string name,int? categoryId, decimal? minPrice, decimal? maxPrice, bool inStockOnly = false);
        public Task<UpdateProductDto> GetProductWithAllDetailsAsync(int productId);
        public Task<ProductDto?> GetByIdAsync(int id);
        public Task<ProductDto> CreateAsync(CreateProductDto product);
        public Task<ProductDto> CreateProductWithVariantsAsync(CreateProductDto product);
        public Task<ProductDto> UpdateAsync(UpdateProductDto product);
        public Task DeleteAsync(int id);
    }
}