using System;
using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs.Admin
{
    public class CouponCreateDto
    {
        [Required(ErrorMessage = "Coupon code is required")]
        [StringLength(50, ErrorMessage = "Coupon code cannot exceed 50 characters")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Discount percent is required")]
        [Range(0, 100, ErrorMessage = "Discount percent must be between 0 and 100")]
        public decimal DiscountPercent { get; set; }

        [Required(ErrorMessage = "Expiry date is required")]
        public DateTime ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
