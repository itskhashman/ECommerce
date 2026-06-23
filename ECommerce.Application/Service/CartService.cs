
using AutoMapper;
using ECommerce.Application.DTOs.Cart;
using ECommerce.Application.Interface.Repository;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities.Users;


namespace ECommerce.Application.Service
{
    public class CartService : ICartService
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;
        private readonly IMapper _mapper;
        public CartService(ICartRepository cartRepository, IProductRepository productRepository, IMapper mapper)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
            _mapper = mapper;
        }
        public async Task<CartDto> CreateCartAsync(int userId)
        {
            var cart = new Cart { UserId = userId };
            cart = await _cartRepository.AddAsync(cart);
            return _mapper.Map<CartDto>(cart);
        }
        public async Task<CartDto> AddItemToCartAsync(int userId, int cartId, int skuId, int quantity)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("Quantity to add must be greater than zero.");
            }

            var product = await _productRepository.GetProductBySkuId(skuId);
            if (product == null)
            {
                throw new KeyNotFoundException("Product associated with this SKU could not be found.");
            }


            var sku = product.Skus?.FirstOrDefault(sk => sk.Id == skuId);

            if (sku == null)
            {
                throw new KeyNotFoundException("The requested product variation (SKU) does not exist.");

            }
            var cart = await _cartRepository.GetCartByIdWithItemsAsync(userId);

            if (cart == null)
            {
                throw new KeyNotFoundException("Cart not found for the specified user.");
            }
            var existingCartItem = cart.CartItems?.FirstOrDefault(c => c.SkuId == skuId);
            int existingQuantity = existingCartItem?.Quantity ?? 0;
            int targetQuantity = existingQuantity + quantity;

            if (targetQuantity > sku.Stock)
            {
                throw new InvalidOperationException($"Not enough stock available. Remaining stock: {sku.Stock}.");
            }

            cart = await _cartRepository.AddItemToCartAsync(cartId, skuId, quantity);
            return _mapper.Map<CartDto>(cart);
        }

        public async Task<CartDto> UpdateCartItemQuantityAsync(int cartId, int skuId, int quantity)
        {
            if (quantity <= 0)
            {
                throw new ArgumentException("Quantity must be greater than zero. Use remove to clear item.");
            }

            var product = await _productRepository.GetProductBySkuId(skuId);
            if (product == null)
            {
                throw new KeyNotFoundException("Product associated with this SKU could not be found.");
            }

            var sku = product.Skus?.FirstOrDefault(sk => sk.Id == skuId);
            if (sku == null)
            {
                throw new KeyNotFoundException("The requested product variation (SKU) does not exist.");
            }

            if (quantity > sku.Stock)
            {
                throw new InvalidOperationException($"Cannot update quantity. Only {sku.Stock} items are available in stock.");
            }

            var cart = await _cartRepository.UpdateCartItemQuantityAsync(cartId, skuId, quantity);
            return _mapper.Map<CartDto>(cart);
        }
        public async Task<CartDto?> GetCartByUserIdAsync(int userId)
        {
            var cart = await _cartRepository.GetCartByIdWithItemsAsync(userId);
            if (cart == null)
            {
                return null;
            }
            return _mapper.Map<CartDto>(cart);
        }
        public async Task<CartDto> RemoveItemFromCartAsync(int cartId, int skuId)
        {
            var cart = await _cartRepository.RemoveItemFromCartAsync(cartId, skuId);
            return _mapper.Map<CartDto>(cart);
        }
        public async Task ClearCartAsync(int cartId)
        {
            await _cartRepository.ClearCartAsync(cartId);
        }
    }
}