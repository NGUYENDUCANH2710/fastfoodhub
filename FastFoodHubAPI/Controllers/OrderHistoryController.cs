using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;

namespace FastFoodHubAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/orders")]
    public class OrderHistoryController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public OrderHistoryController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetOrderHistory()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                // In this database schema, the Order class acts as the order items detail.
                // We use Include(o => o.Product) to load product info.
                var orders = await _context.Orders
                    .Include(o => o.Product)
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .Select(o => new
                    {
                        o.OrderDetailsId,
                        o.OrderNo,
                        o.ProductId,
                        ProductName = o.Product != null ? o.Product.Name : null,
                        ProductPrice = o.Product != null ? o.Product.Price : null,
                        o.Quantity,
                        o.Status,
                        o.PaymentId,
                        o.OrderDate,
                        ItemTotal = (o.Product != null && o.Product.Price.HasValue && o.Quantity.HasValue) 
                            ? o.Product.Price.Value * o.Quantity.Value 
                            : 0
                    })
                    .ToListAsync();

                return Ok(orders);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving your order history.", error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                // Find order matching ID and verify it belongs to the logged-in user
                var order = await _context.Orders
                    .Include(o => o.Product)
                    .FirstOrDefaultAsync(o => o.OrderDetailsId == id && o.UserId == userId);

                if (order == null)
                {
                    return NotFound(new { message = $"Order with ID {id} not found." });
                }

                return Ok(new
                {
                    order.OrderDetailsId,
                    order.OrderNo,
                    order.ProductId,
                    ProductName = order.Product != null ? order.Product.Name : null,
                    ProductPrice = order.Product != null ? order.Product.Price : null,
                    order.Quantity,
                    order.Status,
                    order.PaymentId,
                    order.OrderDate,
                    ItemTotal = (order.Product != null && order.Product.Price.HasValue && order.Quantity.HasValue) 
                        ? order.Product.Price.Value * order.Quantity.Value 
                        : 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving order details.", error = ex.Message });
            }
        }
    }
}
