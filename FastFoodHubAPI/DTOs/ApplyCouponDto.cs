using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs
{
    public class ApplyCouponDto
    {
        [Required(ErrorMessage = "Coupon code is required")]
        public string Code { get; set; } = string.Empty;
    }
}
