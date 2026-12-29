using System;

namespace Hotelbooking.Database.Models;

/// <summary>
/// Printable service token for services attached to a booking.
/// Exactly 1 token is generated per service unit (quantity).
/// </summary>
public partial class TblServiceToken
{
    public int ServiceTokenId { get; set; }

    public int BookingId { get; set; }

    public int BookingServiceId { get; set; }

    /// <summary>
    /// Unique identifier for this token (e.g. BK-20261029-SVC1-1)
    /// </summary>
    public string TokenNumber { get; set; } = null!;

    public string ServiceName { get; set; } = null!;

    public int UnitNumber { get; set; }

    public int TotalUnits { get; set; }

    /// <summary>
    /// "Issued", "Redeemed", "Cancelled"
    /// </summary>
    public string Status { get; set; } = "Issued";

    public DateTime IssuedDate { get; set; } = DateTime.Now;

    public string? IssuedBy { get; set; }

    public string? Remarks { get; set; }

    // Navigation properties
    public virtual TblBooking? Booking { get; set; }

    public virtual TblBookingService? BookingService { get; set; }
}

