using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using FastFoodHubAPI.Controllers;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;

namespace FastFoodHubAPI.Tests
{
    public class CartControllerTests : IDisposable
    {
        private readonly FastfooddbContext _context;

        public CartControllerTests()
        {
            var options = new DbContextOptionsBuilder<FastfooddbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new FastfooddbContext(options);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        [Fact]
        public async Task ApplyCoupon_ShouldApplyCouponToCart_WhenCouponIsValid()
        {
            // Arrange
            int userId = 123;
            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            var controllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var controller = new CartController(_context)
            {
                ControllerContext = controllerContext
            };

            // Seed database with Coupon and Cart item
            var coupon = new Coupon
            {
                CouponId = 1,
                Code = "SAVE10",
                DiscountPercent = 10,
                ExpiryDate = DateTime.Now.AddDays(1),
                IsActive = true
            };
            _context.Coupons.Add(coupon);

            var cartItem = new Cart
            {
                CartId = 10,
                UserId = userId,
                ProductId = 5,
                Quantity = 2
            };
            _context.Carts.Add(cartItem);
            await _context.SaveChangesAsync();

            var applyCouponDto = new ApplyCouponDto
            {
                Code = "SAVE10"
            };

            // Act
            var result = await controller.ApplyCoupon(applyCouponDto);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            dynamic data = okResult.Value;
            Assert.NotNull(data);

            // Verify CouponId was set on the cart item
            var updatedCartItem = await _context.Carts.FirstOrDefaultAsync(c => c.CartId == 10);
            Assert.NotNull(updatedCartItem);
            Assert.Equal(1, updatedCartItem.CouponId);
        }
    }
}
