using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

/// <summary>
/// Adds BookingSource and ServiceTokens to TblBooking without modifying the scaffolded file.
/// Values: "Online" for web bookings, "WalkIn" for staff-created bookings.
/// </summary>
public partial class TblBooking
{
    /// <summary>"Online" or "WalkIn"</summary>
    public string? BookingSource { get; set; } = "WalkIn";

    public virtual ICollection<TblServiceToken> TblServiceTokens { get; set; } = new List<TblServiceToken>();
}
