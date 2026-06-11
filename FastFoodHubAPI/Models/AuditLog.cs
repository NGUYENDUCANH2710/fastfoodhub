using System;

namespace FastFoodHubAPI.Models
{
    public partial class AuditLog
    {
        public int Id { get; set; }

        public int? UserId { get; set; }

        public string Action { get; set; } = string.Empty;

        public string TableName { get; set; } = string.Empty;

        public int? RecordId { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;

        public virtual User? User { get; set; }
    }
}
