using ECommerce.Application.DTOs.ProductImage;
using ECommerce.Application.DTOs.ProductVariant;
using ECommerce.Application.DTOs.ProductVariant.NestedVariant;
using ECommerce.Application.DTOs.ProductVariant.SimpleVariant;
using ECommerce.Application.DTOs.Sku;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.Products
{
    public class UpdateProductDto : BaseDto
    {

        [Range(1, int.MaxValue, ErrorMessage = "Please select a main category")]
        public int MainCategoryId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a subcategory")]
        public int CategoryId { get; set; }

        [RegularExpression(@"^[\u0600-\u06FF\x20-\x40\x5B-\x60\x7B-\x7E]+$", ErrorMessage = "The Name Should contain Arabic letters, numbers, and symbols only")]
        [Required(ErrorMessage = "Name (Arabic) is required")]
        [MaxLength(30)]
        public string NameAr { get; set; } = null!;

        [RegularExpression(@"^(?=.*[a-zA-Z])[\x20-\x7E]+$", ErrorMessage = "The Name must contain at least one English letter, and use only English letters, numbers, and symbols.")]
        [Required(ErrorMessage = "Name (English) is required")]
        [MaxLength(30)]
        public string NameEn { get; set; } = null!;

        [RegularExpression(@"^(?=.*[\u0600-\u06FF])[\u0600-\u06FF\u0750-\u077F\u08A0-\u08FFA-Za-z0-9\s!@#$%^&*()_+=\-`~[\]{}|;':"",./<>?]+$",
        ErrorMessage = "The Description must contain Arabic letters, but can also include English letters, numbers, and symbols.")]
        [Required(ErrorMessage = "Description (Arabic) is required")]
        public string DescriptionAr { get; set; } = null!;

        [RegularExpression(@"^(?=.*[a-zA-Z])[\x20-\x7E]+$", ErrorMessage = "The Description must contain at least one English letter, and use only English letters, numbers, and symbols.")]
        [Required(ErrorMessage = "Description (English) is required")]
        public string DescriptionEn { get; set; } = null!;
        public List<IFormFile>? ImageFiles { get; set; }
        public int? DiscountTypeId { get; set; }
        public string? DiscountTypeName { get; set; }
        public decimal? DiscountAmount { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<ProductVariantDto> ProductVariants { get; set; } = new List<ProductVariantDto>();
        public ICollection<SimpleVariantDto> SimpleProductVariants { get; set; } = new List<SimpleVariantDto>();
        public ICollection<NestedVariantDto> NestedProductVariants { get; set; } = new List<NestedVariantDto>();
        public bool HasNestedVariants { get; set; }
        public ICollection<ProductImageDto> ProductImages { get; set; } = new List<ProductImageDto>();
        public ICollection<SkuDto> Skus { get; set; } = new List<SkuDto>();
    }
}