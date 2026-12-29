using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelBookingMvc.Web.ViewModels;

public class GuestRequestIndexViewModel
{
    public List<GuestRequestListItemViewModel> Requests { get; set; } = new();

    // Filters
    public string? SearchKeyword { get; set; }
    public string? FilterType { get; set; } // "All", "Service", "ExtraBed", "Both"
    public string? FilterStatus { get; set; } // "All", "Pending", "Approved", "In Progress", "Completed", "Rejected"
    public string? FilterDate { get; set; }

    // Summary metrics
    public int TotalRequests { get; set; }
    public int PendingCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
    public decimal TotalApprovedRevenue { get; set; }
}

public class GuestRequestListItemViewModel
{
    public int GuestRequestId { get; set; }
    public string RequestNo { get; set; } = string.Empty;
    public int BookingId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string RequestType { get; set; } = "Service"; // "Service", "ExtraBed", "Both"
    public DateTime RequestDate { get; set; }
    public string Status { get; set; } = "Pending";
    public decimal ServiceTotal { get; set; }
    public decimal ExtraBedTotal { get; set; }
    public decimal TotalAmount { get; set; }
    public int ServiceItemCount { get; set; }
    public int ExtraBedItemCount { get; set; }
}

public class GuestRequestCreateViewModel
{
    public int GuestRequestId { get; set; }

    [Required(ErrorMessage = "Please select an eligible booking.")]
    [Display(Name = "Booking")]
    public int BookingId { get; set; }

    [Required]
    [Display(Name = "Request Type")]
    public string RequestType { get; set; } = "Both"; // "Service", "ExtraBed", "Both"

    [Display(Name = "Request Date")]
    public DateTime RequestDate { get; set; } = DateTime.Now;

    [Display(Name = "General Remarks / Guest Notes")]
    [StringLength(500)]
    public string? Remarks { get; set; }

    // Selected Booking Snapshot Info (for display)
    public string? BookingNo { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? RoomNumber { get; set; }
    public string? RoomTypeName { get; set; }
    public DateTime? CheckInDateTime { get; set; }
    public DateTime? CheckOutDateTime { get; set; }
    public string? BookingStatus { get; set; }
    public decimal ConfiguredExtraBedRate { get; set; }

    // Request Detail Lines
    public List<GuestRequestServiceLineViewModel> Services { get; set; } = new();
    public List<GuestRequestExtraBedLineViewModel> ExtraBeds { get; set; } = new();

    // Summary (Server authoritative)
    public decimal ServiceTotal { get; set; }
    public decimal ExtraBedTotal { get; set; }
    public decimal TotalAmount { get; set; }

    // Dropdown / Lookup sources
    public List<SelectListItem> EligibleBookings { get; set; } = new();
    public List<ServiceCatalogOptionViewModel> AvailableServices { get; set; } = new();
}

public class GuestRequestServiceLineViewModel
{
    public int GuestRequestItemId { get; set; }

    [Required(ErrorMessage = "Please select a service.")]
    public int ServiceId { get; set; }

    public string? ServiceName { get; set; }

    [Range(1, 1000, ErrorMessage = "Quantity must be at least 1.")]
    public decimal Qty { get; set; } = 1;

    [Range(0, 100000000)]
    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime ServiceDate { get; set; } = DateTime.Now;

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class GuestRequestExtraBedLineViewModel
{
    public int GuestRequestItemId { get; set; }

    [Range(1, 10, ErrorMessage = "Extra bed quantity must be at least 1.")]
    public int Qty { get; set; } = 1;

    [Range(0, 100000000)]
    public decimal UnitPrice { get; set; } // Rate per night

    [Required(ErrorMessage = "Start date is required.")]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "End date is required.")]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Range(1, 365, ErrorMessage = "Billable nights must be at least 1.")]
    public int BillableNights { get; set; } = 1;

    public decimal TotalAmount { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class ServiceCatalogOptionViewModel
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class GuestRequestDetailsViewModel
{
    public int GuestRequestId { get; set; }
    public string RequestNo { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public string RequestType { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string? Remarks { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedDate { get; set; }

    // Booking Details
    public int BookingId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public DateTime CheckInDateTime { get; set; }
    public DateTime CheckOutDateTime { get; set; }
    public string BookingStatus { get; set; } = string.Empty;

    // Financial Breakdown
    public decimal ServiceTotal { get; set; }
    public decimal ExtraBedTotal { get; set; }
    public decimal TotalAmount { get; set; }

    // Booking Financial Summary Context
    public decimal BookingInitialRoomPrice { get; set; }
    public decimal BookingTotalApprovedRequests { get; set; }
    public decimal BookingGrandTotal { get; set; }
    public decimal BookingPaidAmount { get; set; }
    public decimal BookingBalanceAmount { get; set; }

    // Line items
    public List<GuestRequestItemViewModel> Items { get; set; } = new();
}

public class GuestRequestItemViewModel
{
    public int GuestRequestItemId { get; set; }
    public string ItemType { get; set; } = "Service";
    public string ItemName { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? BillableNights { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
}
