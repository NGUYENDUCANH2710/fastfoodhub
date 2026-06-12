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

        [Authorize(Roles = "Customer")]
        [HttpGet("my-orders")]
        public async Task<IActionResult> GetMyOrders()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { message = "User ID not found in token." });
            }

            try
            {
                var orders = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .Select(o => new
                    {
                        o.OrderId,
                        o.OrderNo,
                        o.TotalAmount,
                        o.Status,
                        o.PaymentId,
                        o.OrderDate,
                        Items = o.OrderDetails.Select(od => new
                        {
                            od.OrderDetailId,
                            od.ProductId,
                            ProductName = od.Product.Name,
                            ProductPrice = od.UnitPrice,
                            od.Quantity,
                            ItemTotal = od.UnitPrice * od.Quantity
                        })
                    })
                    .ToListAsync();

                return Ok(orders);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving your order history.", error = ex.Message });
            }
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
                var orders = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .Select(o => new
                    {
                        o.OrderId,
                        o.OrderNo,
                        o.TotalAmount,
                        o.Status,
                        o.PaymentId,
                        o.OrderDate,
                        Items = o.OrderDetails.Select(od => new
                        {
                            od.OrderDetailId,
                            od.ProductId,
                            ProductName = od.Product.Name,
                            ProductPrice = od.UnitPrice,
                            od.Quantity,
                            ItemTotal = od.UnitPrice * od.Quantity
                        })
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
                    .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                    .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == userId);

                if (order == null)
                {
                    return NotFound(new { message = $"Order with ID {id} not found." });
                }

                return Ok(new
                {
                    order.OrderId,
                    order.OrderNo,
                    order.TotalAmount,
                    order.Status,
                    order.PaymentId,
                    order.OrderDate,
                    Items = order.OrderDetails.Select(od => new
                    {
                        od.OrderDetailId,
                        od.ProductId,
                        ProductName = od.Product.Name,
                        ProductPrice = od.UnitPrice,
                        od.Quantity,
                        ItemTotal = od.UnitPrice * od.Quantity
                    })
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving order details.", error = ex.Message });
            }
        }
    }
}
