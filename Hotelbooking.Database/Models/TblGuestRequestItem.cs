using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

public partial class TblGuestRequestItem
{
    public int GuestRequestItemId { get; set; }

    public int GuestRequestId { get; set; }

    /// <summary>
    /// "Service" or "ExtraBed"
    /// </summary>
    public string ItemType { get; set; } = "Service";

    public int? ServiceId { get; set; }

    public string ItemName { get; set; } = null!;

    public decimal Qty { get; set; }

    public decimal UnitPrice { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public int? BillableNights { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }

    public int? BookingServiceId { get; set; }

    public DateTime CreatedDate { get; set; }

    public virtual TblGuestRequest GuestRequest { get; set; } = null!;

    public virtual TblService? Service { get; set; }

    public virtual TblBookingService? BookingService { get; set; }
}
