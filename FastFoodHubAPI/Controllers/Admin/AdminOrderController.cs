using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs.Admin;
using FastFoodHubAPI.Services;

namespace FastFoodHubAPI.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/admin/orders")]
    public class AdminOrderController : ControllerBase
    {
        private readonly FastfooddbContext _context;
        private readonly IEmailService _emailService;

        public AdminOrderController(FastfooddbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            try
            {
                var orders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                    .Select(o => new
                    {
                        o.OrderId,
                        o.OrderNo,
                        o.TotalAmount,
                        o.UserId,
                        Customer = o.User == null ? null : new
                        {
                            o.User.UserId,
                            o.User.Name,
                            o.User.Username,
                            o.User.Email,
                            o.User.Mobile,
                            o.User.Address
                        },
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
                return StatusCode(500, new { message = "An error occurred while retrieving orders.", error = ex.Message });
            }
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var order = await _context.Orders
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.OrderId == id);

                if (order == null)
                {
                    return NotFound(new { message = $"Order with ID {id} not found." });
                }

                string oldStatus = order.Status ?? "Pending";
                order.Status = request.Status;
                await _context.SaveChangesAsync();

                // Send email notification to user asynchronously
                if (order.User != null && !string.IsNullOrEmpty(order.User.Email))
                {
                    string toEmail = order.User.Email;
                    string subject = $"Cập nhật trạng thái đơn hàng #{order.OrderNo} - FastFoodHub";
                    string emailBody = $@"
                        <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #eee; padding: 20px; border-radius: 8px;'>
                            <h2 style='color: #007bff; text-align: center;'>Cập nhật trạng thái đơn hàng</h2>
                            <p>Chào <b>{order.User.Name ?? "khách hàng"}</b>,</p>
                            <p>Trạng thái đơn hàng của bạn đã được cập nhật.</p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'/>
                            <p>Mã đơn hàng: <b>{order.OrderNo}</b></p>
                            <p>Trạng thái cũ: <span style='color: #888;'>{oldStatus}</span></p>
                            <p>Trạng thái mới: <span style='color: #007bff; font-weight: bold;'>{request.Status}</span></p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'/>
                            <p style='font-size: 13px; color: #666; text-align: center;'>Cảm ơn bạn đã đồng hành cùng FastFoodHub!</p>
                        </div>";

                    _ = Task.Run(async () =>
                    {
                        await _emailService.SendEmailAsync(toEmail, subject, emailBody);
                    });
                }

                return Ok(new { message = "Order status updated successfully.", orderId = order.OrderId, status = order.Status });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating order status.", error = ex.Message });
            }
        }
    }
}
