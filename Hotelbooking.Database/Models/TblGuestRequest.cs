using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.Models;

public partial class TblGuestRequest
{
    public int GuestRequestId { get; set; }

    public string RequestNo { get; set; } = null!;

    public int BookingId { get; set; }

    /// <summary>
    /// "Service", "ExtraBed", or "Both"
    /// </summary>
    public string RequestType { get; set; } = "Service";

    public DateTime RequestDate { get; set; }

    /// <summary>
    /// "Pending", "Approved", "In Progress", "Completed", "Rejected"
    /// </summary>
    public string Status { get; set; } = "Pending";

    public decimal ServiceTotal { get; set; }

    public decimal ExtraBedTotal { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Remarks { get; set; }

    public string? ApprovedBy { get; set; }

    public DateTime? ApprovedDate { get; set; }

    public DateTime CreatedDate { get; set; }

    public virtual TblBooking Booking { get; set; } = null!;

    public virtual ICollection<TblGuestRequestItem> TblGuestRequestItems { get; set; } = new List<TblGuestRequestItem>();

    public virtual ICollection<TblBookingService> TblBookingServices { get; set; } = new List<TblBookingService>();
}
