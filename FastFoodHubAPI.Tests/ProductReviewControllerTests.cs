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
    public class ProductReviewControllerTests : IDisposable
    {
        private readonly FastfooddbContext _context;

        public ProductReviewControllerTests()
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
        public async Task CreateReview_ShouldReturnBadRequest_WhenUserHasNotPurchasedProduct()
        {
            // Arrange
            int userId = 456;
            var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            var controllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var controller = new ProductReviewController(_context)
            {
                ControllerContext = controllerContext
            };

            // Seed a product but do NOT seed any orders for this user
            var product = new Product
            {
                ProductId = 99,
                Name = "Burger Test",
                Price = 5.99m,
                IsActive = true
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            var reviewDto = new ReviewCreateDto
            {
                ProductId = 99,
                Rating = 5,
                Comment = "Delicious!"
            };

            // Act
            var result = await controller.CreateReview(reviewDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            dynamic data = badRequestResult.Value;
            Assert.NotNull(data);
            
            // Verify DB doesn't have any review added
            var reviewCount = await _context.Reviews.CountAsync();
            Assert.Equal(0, reviewCount);
        }
    }
}
