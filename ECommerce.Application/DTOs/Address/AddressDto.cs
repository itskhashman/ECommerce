
using ECommerce.Application.DTOs.Lookups;
using ECommerce.Application.DTOs.User;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerce.Application.DTOs.Address
{
    public class AddressDto : BaseDto
    {
        public int? UserId { get; set; }
        public UserDto? User { get; set; }
        [Required]
        [MaxLength(150)]
        public string Street { get; set; } = null!;
        [Required]
        [MaxLength(10)]
        public string PostalCode { get; set; } = null!;
        public int CityId { get; set; }
        public CityDto? City { get; set; }
        [MaxLength(30)]
        public string? Label { get; set; }
        public bool IsDefault { get; set; }
    }
}
