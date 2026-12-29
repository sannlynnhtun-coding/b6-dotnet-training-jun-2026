using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

public partial class TblBookingDetail
{
    public int BookingDetailId { get; set; }

    public int BookingId { get; set; }

    public int RoomId { get; set; }

    public DateTime CheckInDateTime { get; set; }

    public DateTime CheckOutDateTime { get; set; }

    /// <summary>
    /// "Nightly" or "Hourly"
    /// </summary>
    public string PricingMode { get; set; } = "Nightly";

    /// <summary>
    /// Number of nights (Nightly) or hours (Hourly) that were billed.
    /// </summary>
    public decimal BillableUnits { get; set; }

    public decimal RoomPrice { get; set; }

    public int ExtraBedQty { get; set; }

    public decimal ExtraBedPrice { get; set; }

    public decimal TotalRoomPrice { get; set; }

    public string? Remarks { get; set; }

    public virtual TblBooking? Booking { get; set; }

    public virtual TblRoom? Room { get; set; }

    public virtual ICollection<TblBookingService> TblBookingServices { get; set; } = [];

    public virtual ICollection<TblRoomTransfer> TblRoomTransfers { get; set; } = [];
}