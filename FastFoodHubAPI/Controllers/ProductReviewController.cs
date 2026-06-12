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
    [ApiController]
    public class ProductReviewController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public ProductReviewController(FastfooddbContext context)
        {
            _context = context;
        }

        [Authorize]
        [HttpPost("api/reviews")]
        public async Task<IActionResult> CreateReview([FromBody] ReviewCreateDto request)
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
                // Check if product exists and is active
                var productExists = await _context.Products.AnyAsync(p => p.ProductId == request.ProductId);
                if (!productExists)
                {
                    return NotFound(new { message = "Sản phẩm không tồn tại." });
                }

                // Check if user has purchased this product
                var hasPurchased = await _context.OrderDetails.AnyAsync(od => od.Order.UserId == userId && od.ProductId == request.ProductId);
                if (!hasPurchased)
                {
                    return BadRequest(new { message = "Bạn chỉ có thể đánh giá sản phẩm đã từng mua." });
                }

                var review = new Review
                {
                    ProductId = request.ProductId,
                    UserId = userId,
                    Rating = request.Rating,
                    Comment = request.Comment,
                    CreatedDate = DateTime.Now
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Đánh giá sản phẩm thành công.", reviewId = review.Id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating review.", error = ex.Message });
            }
        }

        [HttpGet("api/products/{id}/reviews")]
        public async Task<IActionResult> GetProductReviews(int id)
        {
            try
            {
                // Check if product exists
                var productExists = await _context.Products.AnyAsync(p => p.ProductId == id);
                if (!productExists)
                {
                    return NotFound(new { message = "Sản phẩm không tồn tại." });
                }

                var reviews = await _context.Reviews
                    .AsNoTracking()
                    .Include(r => r.User)
                    .Where(r => r.ProductId == id)
                    .OrderByDescending(r => r.CreatedDate)
                    .Select(r => new
                    {
                        r.Id,
                        r.ProductId,
                        r.UserId,
                        CustomerName = r.User.Name ?? r.User.Username,
                        r.Rating,
                        r.Comment,
                        r.CreatedDate
                    })
                    .ToListAsync();

                return Ok(reviews);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving reviews.", error = ex.Message });
            }
        }
    }
}
