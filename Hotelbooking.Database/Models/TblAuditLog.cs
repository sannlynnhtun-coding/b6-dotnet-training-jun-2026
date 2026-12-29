using System;

namespace Hotelbooking.Database.Models;

public partial class TblAuditLog
{
    public long AuditLogId { get; set; }

    public int? UserId { get; set; }

    public string? Username { get; set; }

    public string Action { get; set; } = null!;

    public string Module { get; set; } = null!;

    public string? Details { get; set; }

    public string? IpAddress { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    public virtual TblUser? User { get; set; }
}
