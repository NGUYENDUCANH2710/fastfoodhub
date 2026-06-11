using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs
{
    public class CheckoutRequestDTO
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Card number cannot exceed 50 characters")]
        public string? CardNo { get; set; }

        [StringLength(50, ErrorMessage = "Expiry date cannot exceed 50 characters")]
        public string? ExpiryDate { get; set; }

        public int? CvvNo { get; set; }

        [Required(ErrorMessage = "Address is required")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "PaymentMode is required")]
        [StringLength(50, ErrorMessage = "Payment mode cannot exceed 50 characters")]
        public string PaymentMode { get; set; } = string.Empty;
    }
}
