using System;
using System.Collections.Generic;

namespace FastFoodHubAPI.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public string? OrderNo { get; set; }

    public int? UserId { get; set; }

    public DateTime? OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Status { get; set; }

    public int? PaymentId { get; set; }

    public int? CouponId { get; set; }

    public virtual User? User { get; set; }

    public virtual Payment? Payment { get; set; }

    public virtual Coupon? Coupon { get; set; }

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
