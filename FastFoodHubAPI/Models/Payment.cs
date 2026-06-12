using System;
using System.Collections.Generic;

namespace FastFoodHubAPI.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public string? PaymentMode { get; set; }

    public string? TransactionId { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime? PaymentDate { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
