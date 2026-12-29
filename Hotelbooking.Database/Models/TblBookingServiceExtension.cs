using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

/// <summary>
/// Partial extension for TblBookingService — adds custom service name, notes, and token navigation.
/// </summary>
public partial class TblBookingService
{
    /// <summary>
    /// Custom service name entered by staff when not using a fixed master service,
    /// or custom label for this specific booking.
    /// </summary>
    public string? CustomServiceName { get; set; }

    /// <summary>
    /// Optional service notes, special instructions, or description.
    /// </summary>
    public string? Notes { get; set; }

    public virtual ICollection<TblServiceToken> TblServiceTokens { get; set; } = new List<TblServiceToken>();
}

