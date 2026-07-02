

using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application.DTOs.ProductVariant.NestedVariant
{
    public class NestedSubOptionDto : BaseDto
    {
        public int ProductVariantId { get; set; }
        public string NameEn { get; set; } = null!;
        public string NameAr { get; set; } = null!;
        [Range(0.01, (double)decimal.MaxValue, ErrorMessage = "Price must be greater than 0.")]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Stock must be greater than 0.")]
        public int Stock { get; set; }
    }
}