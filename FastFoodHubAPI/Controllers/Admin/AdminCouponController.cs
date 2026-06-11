using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastFoodHubAPI.Models;
using FastFoodHubAPI.DTOs.Admin;

namespace FastFoodHubAPI.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/admin/coupons")]
    public class AdminCouponController : ControllerBase
    {
        private readonly FastfooddbContext _context;

        public AdminCouponController(FastfooddbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetCoupons()
        {
            try
            {
                var coupons = await _context.Coupons.ToListAsync();
                return Ok(coupons);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving coupons.", error = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateCoupon([FromBody] CouponCreateDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                // Check if coupon code already exists
                var exists = await _context.Coupons.AnyAsync(c => c.Code.ToLower() == request.Code.ToLower());
                if (exists)
                {
                    return BadRequest(new { message = $"Coupon with code '{request.Code}' already exists." });
                }

                var coupon = new Coupon
                {
                    Code = request.Code,
                    DiscountPercent = request.DiscountPercent,
                    ExpiryDate = request.ExpiryDate,
                    IsActive = request.IsActive
                };

                _context.Coupons.Add(coupon);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(CreateCoupon), new { id = coupon.CouponId }, coupon);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the coupon.", error = ex.Message });
            }
        }
    }
}
