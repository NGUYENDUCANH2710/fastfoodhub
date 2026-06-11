using System;
using System.Collections.Generic;

namespace FastFoodHubAPI.Models
{
    public partial class Coupon
    {
        public int CouponId { get; set; }

        public string Code { get; set; } = string.Empty;

        public decimal? DiscountPercent { get; set; }

        public DateTime ExpiryDate { get; set; }

        public bool IsActive { get; set; } = true;

        public virtual ICollection<Cart> Carts { get; set; } = new List<Cart>();

        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
