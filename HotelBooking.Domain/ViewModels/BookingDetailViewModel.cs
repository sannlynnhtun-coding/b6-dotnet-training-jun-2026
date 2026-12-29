using System;
using System.Collections.Generic;

namespace HotelBookingMvc.Web.ViewModels;

public class BookingServiceDetailViewModel
{
    public int BookingServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public DateTime? ServiceDate { get; set; }
}

/// <summary>
/// Lightweight summary of a single Guest Request shown on the Booking Details page.
/// </summary>
public class GuestRequestSummaryItemViewModel
{
    public int GuestRequestId { get; set; }
    public string RequestNo { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public string RequestType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal ServiceTotal { get; set; }
    public decimal ExtraBedTotal { get; set; }
    public decimal TotalAmount { get; set; }
}

public class BookingDetailViewModel
{
    public int BookingId { get; set; }

    public string BookingNo { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string? CustomerPhone { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public string RoomTypeName { get; set; } = string.Empty;

    public DateTime CheckInDateTime { get; set; }

    public DateTime CheckOutDateTime { get; set; }

    /// <summary>"Nightly" or "Hourly"</summary>
    public string PricingMode { get; set; } = "Nightly";

    /// <summary>Number of nights or hours that were billed.</summary>
    public decimal BillableUnits { get; set; }

    public decimal RoomRate { get; set; }           // per night or per hour

    public int ExtraBedQty { get; set; }

    public decimal ExtraBedPrice { get; set; }      // per-unit extra-bed rate

    public decimal RoomSubtotal { get; set; }       // RoomRate × BillableUnits

    public decimal ExtraBedSubtotal { get; set; }   // ExtraBedPrice × ExtraBedQty × BillableUnits

    // Early Check-In Adjustments
    public DateTime? StandardCheckInDateTime { get; set; }
    public DateTime? ActualCheckInDateTime { get; set; }
    public int? EarlyCheckInMinutes { get; set; }
    public decimal EarlyCheckInCharge { get; set; } = 0m;
    public string? EarlyCheckInRemarks { get; set; }

    // Late Check-Out Adjustments
    public DateTime? StandardCheckOutDateTime { get; set; }
    public DateTime? ActualCheckOutDateTime { get; set; }
    public int? LateCheckOutMinutes { get; set; }
    public decimal LateCheckOutCharge { get; set; } = 0m;
    public string? LateCheckOutRemarks { get; set; }

    public decimal ServicesSubtotal { get; set; }

    /// <summary>Sum of all approved/in-progress/completed Guest Request charges for this booking.</summary>
    public decimal ApprovedRequestsTotal { get; set; }

    public decimal Amount { get; set; }             // grand total (rooms + adjustments + initial services + approved guest requests)

    public string Status { get; set; } = string.Empty;

    public string? Remarks { get; set; }

    public DateTime BookingDate { get; set; }

    public List<BookingServiceDetailViewModel> Services { get; set; } = new();

    /// <summary>All guest requests for this booking (all statuses), shown in the Guest Requests panel.</summary>
    public List<GuestRequestSummaryItemViewModel> GuestRequestSummaries { get; set; } = new();

    public int ServiceTokensCount { get; set; }
}
