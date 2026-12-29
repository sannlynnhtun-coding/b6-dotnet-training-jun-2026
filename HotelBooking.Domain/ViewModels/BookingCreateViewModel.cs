using Hotelbooking.Database.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HotelBookingMvc.Web.ViewModels;

public class BookingCreateViewModel
{
    public int BookingId { get; set; }

    public string? BookingNo { get; set; }

    [Required(ErrorMessage = "Please select a customer.")]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Check-in date and time is required.")]
    [Display(Name = "Check-in Date & Time")]
    public DateTime CheckInDateTime { get; set; }

    [Required(ErrorMessage = "Check-out date and time is required.")]
    [Display(Name = "Check-out Date & Time")]
    public DateTime CheckOutDateTime { get; set; }

    [Required(ErrorMessage = "Pricing mode is required.")]
    [Display(Name = "Pricing Mode")]
    public string PricingMode { get; set; } = "Nightly";   // "Nightly" | "Hourly"

    [Required(ErrorMessage = "Please select a room.")]
    [Display(Name = "Room")]
    public int RoomId { get; set; }

    // Server-calculated — not trusted from the browser
    public decimal RoomRate { get; set; }           // rate per night or per hour

    public decimal BillableUnits { get; set; }      // nights or hours

    public int ExtraBedQty { get; set; } = 0;

    public decimal ExtraBedPrice { get; set; } = 0;

    // Early Check-In Adjustments (Task 4)
    public bool HasEarlyCheckIn { get; set; } = false;

    public DateTime? StandardCheckInDateTime { get; set; }

    public DateTime? ActualCheckInDateTime { get; set; }

    public int? EarlyCheckInMinutes { get; set; }

    [Range(0, 10000000, ErrorMessage = "Early check-in charge cannot be negative.")]
    public decimal EarlyCheckInCharge { get; set; } = 0m;

    public string? EarlyCheckInRemarks { get; set; }

    // Late Check-Out Adjustments (Task 4)
    public bool HasLateCheckOut { get; set; } = false;

    public DateTime? StandardCheckOutDateTime { get; set; }

    public DateTime? ActualCheckOutDateTime { get; set; }

    public int? LateCheckOutMinutes { get; set; }

    [Range(0, 10000000, ErrorMessage = "Late check-out charge cannot be negative.")]
    public decimal LateCheckOutCharge { get; set; } = 0m;

    public string? LateCheckOutRemarks { get; set; }

    // Final total amount
    public decimal Amount { get; set; }

    public string? Remarks { get; set; }
    public string BookingSource { get; set; } = "WalkIn";

    public List<SelectListItem> Customers { get; set; } = new();
    public List<SelectListItem> Rooms { get; set; } = new();
    public List<BookingServiceSelectionViewModel> Services { get; set; } = new();

    // Master services available to choose from in dynamic service rows
    public List<TblService> AvailableServices { get; set; } = new();
}
