using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs
{
    public class UserProfileUpdateDto
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Address cannot exceed 100 characters")]
        public string? Address { get; set; }

        [StringLength(50, ErrorMessage = "Mobile cannot exceed 50 characters")]
        public string? Mobile { get; set; }

        [StringLength(20, ErrorMessage = "PostCode cannot exceed 20 characters")]
        public string? PostCode { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "New password must be at least 6 characters long")]
        public string? Password { get; set; }
    }
}
