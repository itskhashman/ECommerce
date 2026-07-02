

using ECommerce.Application.DTOs.Wishlist;

namespace ECommerce.Application.Interfaces
{
    public interface IWishlistService
    {
        public Task<WishlistDto?> CreateWishlistAsync(int userId);
        public Task AddItemToWishlistAsync(int wishlistId, WishlistItemDto wishlistItemDto);
        public Task<WishlistDto?> GetWishlistByUserIdAsync(int userId);
        public Task RemoveItemFromWishlistAsync(int userId, int productId);
        public Task ClearWishlistAsync(int wishlistId);
    }
}