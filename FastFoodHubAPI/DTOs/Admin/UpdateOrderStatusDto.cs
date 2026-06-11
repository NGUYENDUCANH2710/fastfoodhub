using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs.Admin
{
    public class UpdateOrderStatusDto
    {
        [Required(ErrorMessage = "Status is required")]
        [RegularExpression("^(Pending|Processing|Confirmed|Shipping|Completed|Cancelled)$", ErrorMessage = "Status must be either 'Pending', 'Processing', 'Confirmed', 'Shipping', 'Completed', or 'Cancelled'")]
        public string Status { get; set; } = string.Empty;
    }
}
