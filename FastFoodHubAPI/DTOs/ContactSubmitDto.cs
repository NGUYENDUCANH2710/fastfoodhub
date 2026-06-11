using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs
{
    public class ContactSubmitDto
    {
        [Required(ErrorMessage = "Tên không được để trống.")]
        [StringLength(50, ErrorMessage = "Tên không được vượt quá 50 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email không được để trống.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        [StringLength(50, ErrorMessage = "Email không được vượt quá 50 ký tự.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tiêu đề không được để trống.")]
        [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nội dung không được để trống.")]
        public string Message { get; set; } = string.Empty;
    }
}
