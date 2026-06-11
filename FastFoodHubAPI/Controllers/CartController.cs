using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;

namespace FastFoodHubAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [ApiController]
    [Route("api/cart")]
    public class CartController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public CartController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var cartItems = await _context.Carts
                    .Include(c => c.Product)
                    .Where(c => c.UserId == userId)
                    .Select(c => new
                    {
                        c.CartId,
                        c.ProductId,
                        c.Quantity,
                        c.CouponId,
                        Product = c.Product == null ? null : new
                        {
                            c.Product.ProductId,
                            c.Product.Name,
                            c.Product.Price,
                            c.Product.ImageUrl,
                            c.Product.Quantity
                        },
                        TotalPrice = (c.Product != null && c.Product.Price.HasValue && c.Quantity.HasValue)
                            ? c.Product.Price.Value * c.Quantity.Value
                            : 0
                    })
                    .ToListAsync();

                decimal totalPrice = cartItems.Sum(c => c.TotalPrice);
                decimal discountPercent = 0;
                decimal discountAmount = 0;
                decimal grandTotal = totalPrice;

                var firstCartItemWithCoupon = await _context.Carts
                    .Include(c => c.Coupon)
                    .Where(c => c.UserId == userId && c.CouponId != null)
                    .FirstOrDefaultAsync();

                if (firstCartItemWithCoupon != null && firstCartItemWithCoupon.Coupon != null)
                {
                    var coupon = firstCartItemWithCoupon.Coupon;
                    if (coupon.IsActive && coupon.ExpiryDate >= DateTime.Now)
                    {
                        discountPercent = coupon.DiscountPercent ?? 0;
                        discountAmount = totalPrice * (discountPercent / 100);
                        grandTotal = totalPrice - discountAmount;
                    }
                }

                return Ok(new
                {
                    items = cartItems,
                    totalPrice = totalPrice,
                    discountPercent = discountPercent,
                    discountAmount = discountAmount,
                    grandTotal = grandTotal
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving your cart.", error = ex.Message });
            }
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddToCart([FromBody] CartAddRequestDTO request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var product = await _context.Products.FindAsync(request.ProductId);
                if (product == null || product.IsActive != true)
                {
                    return BadRequest(new { message = "Product not found or is currently inactive." });
                }

                if (product.Quantity < request.Quantity)
                {
                    return BadRequest(new { message = $"Insufficient stock. Only {product.Quantity} items left." });
                }

                var cartItem = await _context.Carts
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId);

                if (cartItem != null)
                {
                    int newQuantity = (cartItem.Quantity ?? 0) + request.Quantity;
                    if (product.Quantity < newQuantity)
                    {
                        return BadRequest(new { message = $"Cannot add more. Total quantity in cart ({newQuantity}) would exceed stock ({product.Quantity})." });
                    }
                    cartItem.Quantity = newQuantity;
                }
                else
                {
                    var existingCouponId = await _context.Carts
                        .Where(c => c.UserId == userId && c.CouponId != null)
                        .Select(c => c.CouponId)
                        .FirstOrDefaultAsync();

                    cartItem = new Cart
                    {
                        UserId = userId,
                        ProductId = request.ProductId,
                        Quantity = request.Quantity,
                        CouponId = existingCouponId
                    };
                    _context.Carts.Add(cartItem);
                }

                await _context.SaveChangesAsync();
                return Ok(new { message = "Product added to cart successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while adding to your cart.", error = ex.Message });
            }
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateCart([FromBody] CartUpdateRequestDTO request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var cartItem = await _context.Carts
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId);

                if (cartItem == null)
                {
                    return NotFound(new { message = "Product not found in your cart." });
                }

                if (request.Quantity == 0)
                {
                    _context.Carts.Remove(cartItem);
                    await _context.SaveChangesAsync();
                    return Ok(new { message = "Product removed from cart." });
                }

                var product = await _context.Products.FindAsync(request.ProductId);
                if (product == null || product.IsActive != true)
                {
                    return BadRequest(new { message = "Product not found or is currently inactive." });
                }

                if (product.Quantity < request.Quantity)
                {
                    return BadRequest(new { message = $"Insufficient stock. Only {product.Quantity} items left." });
                }

                cartItem.Quantity = request.Quantity;
                await _context.SaveChangesAsync();

                return Ok(new { message = "Cart updated successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating your cart.", error = ex.Message });
            }
        }

        [HttpDelete("remove/{productId}")]
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var cartItem = await _context.Carts
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

                if (cartItem == null)
                {
                    return NotFound(new { message = "Product not found in your cart." });
                }

                _context.Carts.Remove(cartItem);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Product removed from cart successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while removing the product from your cart.", error = ex.Message });
            }
        }

        [HttpPost("apply-coupon")]
        public async Task<IActionResult> ApplyCoupon([FromBody] ApplyCouponDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var coupon = await _context.Coupons
                    .FirstOrDefaultAsync(c => c.Code.ToLower() == request.Code.ToLower());

                if (coupon == null)
                {
                    return BadRequest(new { message = "Invalid coupon code." });
                }

                if (!coupon.IsActive)
                {
                    return BadRequest(new { message = "This coupon is inactive." });
                }

                if (coupon.ExpiryDate < DateTime.Now)
                {
                    return BadRequest(new { message = "This coupon has expired." });
                }

                var userCartItems = await _context.Carts
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                if (!userCartItems.Any())
                {
                    return BadRequest(new { message = "Your cart is empty. Cannot apply coupon." });
                }

                foreach (var item in userCartItems)
                {
                    item.CouponId = coupon.CouponId;
                }

                await _context.SaveChangesAsync();

                return Ok(new { message = $"Coupon '{coupon.Code}' applied successfully.", discountPercent = coupon.DiscountPercent });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while applying the coupon.", error = ex.Message });
            }
        }
    }
}
