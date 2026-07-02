using System.ComponentModel.DataAnnotations;


namespace ECommerce.Application.DTOs.Sku
{
    public class CreateSkuDto : BaseDto
    {
        public int ProductId { get; set; }
        [Required]
        [MaxLength(50)]
        public string SkuCode { get; set; } = null!;
        [Range(0, double.MaxValue, ErrorMessage = "Price cannot be negative.")]
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; } = true;
        public decimal? Weight { get; set; }
        public int? LowStockThreshold { get; set; }


    }
}