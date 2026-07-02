using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.ProductVariantOption
{
    public class CreateProductVariantOptionDto
    {
        [Required]
        [MaxLength(30)]
        public string NameEn { get; set; } = null!;
        [Required]
        [MaxLength(30)]
        public string NameAr { get; set; } = null!;
        public int? SortOrder { get; set; }
        [MaxLength(8)]
        public string? HexColor { get; set; }
    }
}