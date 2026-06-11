using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs;
using FastFoodHubAPI.Services;

namespace FastFoodHubAPI.Controllers
{
    [Authorize(Roles = "Customer")]
    [ApiController]
    [Route("api/checkout")]
    public class CheckoutController : ControllerBase
    {
        private readonly FastfooddbContext _context;
        private readonly IAuditLogService _auditLogService;
        private readonly IEmailService _emailService;

        public CheckoutController(FastfooddbContext context, IAuditLogService auditLogService, IEmailService emailService)
        {
            _context = context;
            _auditLogService = auditLogService;
            _emailService = emailService;
        }

        [HttpPost]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequestDTO request)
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

            // Start transaction
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. Get user's cart items
                var cartItems = await _context.Carts
                    .Include(c => c.Product)
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                if (cartItems == null || !cartItems.Any())
                {
                    return BadRequest(new { message = "Your cart is empty. Cannot checkout." });
                }

                // 2. Validate stock for all products in cart
                foreach (var item in cartItems)
                {
                    if (item.Product == null || item.Product.IsActive != true)
                    {
                        return BadRequest(new { message = $"Product '{item.Product?.Name ?? "Unknown"}' is inactive or not available." });
                    }
                    if (item.Product.Quantity < item.Quantity)
                    {
                        return BadRequest(new { message = $"Insufficient stock for product '{item.Product.Name}'. Available: {item.Product.Quantity}, requested: {item.Quantity}." });
                    }
                }

                // 3. Save Payment
                var payment = new Payment
                {
                    Name = request.Name,
                    CardNo = request.CardNo,
                    ExpiryDate = request.ExpiryDate,
                    CvvNo = request.CvvNo,
                    Address = request.Address,
                    PaymentMode = request.PaymentMode
                };
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync(); // sets payment.PaymentId

                // 4. Create Order records and deduct stock
                var ordersCreated = new List<Order>();
                foreach (var item in cartItems)
                {
                    // Deduct stock quantity in Product
                    item.Product!.Quantity -= item.Quantity;

                    // Generate a unique OrderNo for each row to satisfy the unique index on OrderNo in the database
                    string orderNo = "ORD-" + Guid.NewGuid().ToString().Replace("-", "").Substring(0, 16).ToUpper();

                    var order = new Order
                    {
                        OrderNo = orderNo,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UserId = userId,
                        Status = "Pending",
                        PaymentId = payment.PaymentId,
                        OrderDate = DateTime.Now,
                        CouponId = item.CouponId
                    };

                    _context.Orders.Add(order);
                    ordersCreated.Add(order);
                }

                // 5. Clear cart of this user
                _context.Carts.RemoveRange(cartItems);

                // 6. Save changes and commit transaction
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // Log Checkout Action for each order details record
                foreach (var order in ordersCreated)
                {
                    _auditLogService.LogAction(userId, "Checkout", "orders", order.OrderDetailsId);
                }

                // Send Confirmation Email to user
                var user = await _context.Users.FindAsync(userId);
                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    // Calculate total and items
                    decimal totalPriceBeforeDiscount = cartItems.Sum(c => (c.Product?.Price ?? 0) * (c.Quantity ?? 0));
                    decimal discountPercent = 0;
                    
                    var firstCartItemWithCoupon = cartItems.FirstOrDefault(c => c.CouponId != null);
                    if (firstCartItemWithCoupon != null)
                    {
                        var coupon = await _context.Coupons.FindAsync(firstCartItemWithCoupon.CouponId);
                        if (coupon != null && coupon.IsActive && coupon.ExpiryDate >= DateTime.Now)
                        {
                            discountPercent = coupon.DiscountPercent ?? 0;
                        }
                    }
                    
                    decimal discountAmount = totalPriceBeforeDiscount * (discountPercent / 100);
                    decimal grandTotal = totalPriceBeforeDiscount - discountAmount;

                    // Build item rows
                    string itemRowsHtml = "";
                    foreach (var item in cartItems)
                    {
                        var productName = item.Product?.Name ?? "Sản phẩm";
                        var price = item.Product?.Price ?? 0;
                        var qty = item.Quantity ?? 0;
                        var rowTotal = price * qty;
                        itemRowsHtml += $@"
                            <tr>
                                <td style='padding: 8px; border-bottom: 1px solid #ddd;'>{productName}</td>
                                <td style='padding: 8px; border-bottom: 1px solid #ddd; text-align: center;'>{qty}</td>
                                <td style='padding: 8px; border-bottom: 1px solid #ddd; text-align: right;'>{price:N0}đ</td>
                                <td style='padding: 8px; border-bottom: 1px solid #ddd; text-align: right;'>{rowTotal:N0}đ</td>
                            </tr>";
                    }

                    // Build order codes list
                    var orderCodesList = ordersCreated.Select(o => $"<li><b>{o.OrderNo}</b></li>");
                    string orderCodesHtml = $"<ul>{string.Join("", orderCodesList)}</ul>";

                    string emailBody = $@"
                        <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #eee; padding: 20px; border-radius: 8px;'>
                            <h2 style='color: #ff5722; text-align: center;'>Cảm ơn bạn đã đặt hàng tại FastFoodHub!</h2>
                            <p>Chào <b>{user.Name ?? "khách hàng"}</b>,</p>
                            <p>Đơn hàng của bạn đã được tiếp nhận thành công và đang được chuẩn bị.</p>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'/>
                            <h4>Mã đơn hàng của bạn:</h4>
                            {orderCodesHtml}
                            <h4 style='color: #333; margin-top: 20px;'>Chi tiết đơn hàng:</h4>
                            <table style='width: 100%; border-collapse: collapse;'>
                                <thead>
                                    <tr style='background-color: #f2f2f2; font-size: 14px;'>
                                        <th style='padding: 8px; border-bottom: 2px solid #ddd; text-align: left;'>Món ăn</th>
                                        <th style='padding: 8px; border-bottom: 2px solid #ddd; text-align: center;'>SL</th>
                                        <th style='padding: 8px; border-bottom: 2px solid #ddd; text-align: right;'>Đơn giá</th>
                                        <th style='padding: 8px; border-bottom: 2px solid #ddd; text-align: right;'>Thành tiền</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {itemRowsHtml}
                                </tbody>
                            </table>
                            <div style='text-align: right; margin-top: 20px; font-size: 15px; line-height: 1.6;'>
                                <p style='margin: 5px 0;'>Tạm tính: <b>{totalPriceBeforeDiscount:N0}đ</b></p>
                                {(discountPercent > 0 ? $"<p style='margin: 5px 0; color: red;'>Giảm giá ({discountPercent}%): <b>-{discountAmount:N0}đ</b></p>" : "")}
                                <p style='margin: 5px 0; font-size: 18px; color: #ff5722;'>Tổng tiền: <b>{grandTotal:N0}đ</b></p>
                            </div>
                            <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'/>
                            <p style='font-size: 13px; color: #666; text-align: center;'>Nếu bạn có bất kỳ câu hỏi nào, vui lòng liên hệ với chúng tôi qua số điện thoại hỗ trợ hoặc phản hồi trực tiếp email này.</p>
                            <p style='text-align: center; margin-top: 20px;'><b>Chúc bạn ngon miệng!</b><br/>Đội ngũ FastFoodHub</p>
                        </div>";

                    string toEmail = user.Email;
                    string subject = "Xác nhận đơn hàng thành công - FastFoodHub";

                    _ = Task.Run(async () =>
                    {
                        await _emailService.SendEmailAsync(toEmail, subject, emailBody);
                    });
                }

                return Ok(new
                {
                    message = "Checkout completed successfully.",
                    paymentId = payment.PaymentId,
                    orders = ordersCreated.Select(o => new
                    {
                        o.OrderNo,
                        o.ProductId,
                        o.Quantity,
                        o.Status,
                        o.OrderDate,
                        o.CouponId
                    })
                });
            }
            catch (Exception ex)
            {
                // Rollback transaction in case of error
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "An error occurred during checkout.", error = ex.Message });
            }
        }
    }
}
