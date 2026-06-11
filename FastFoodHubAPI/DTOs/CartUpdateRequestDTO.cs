using System.ComponentModel.DataAnnotations;

namespace FastFoodHubAPI.DTOs
{
    public class CartUpdateRequestDTO
    {
        [Required(ErrorMessage = "ProductId is required")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Quantity is required")]
        [Range(0, int.MaxValue, ErrorMessage = "Quantity must be 0 or greater")]
        public int Quantity { get; set; }
    }
}
