using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelBookingMvc.Web.ViewModels;

public class RoomPriceFormViewModel
{
    public int RoomPriceId { get; set; }

    [Required(ErrorMessage = "Please select a room type.")]
    [Display(Name = "Room Type")]
    public int RoomTypeId { get; set; }

    [Required(ErrorMessage = "Price name is required.")]
    [StringLength(100, ErrorMessage = "Price name cannot exceed 100 characters.")]
    [Display(Name = "Price Name")]
    public string PriceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Effective date is required.")]
    [Display(Name = "Effective Date")]
    public DateOnly EffectiveDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Please select a pricing type.")]
    [Display(Name = "Pricing Type")]
    public string PricingType { get; set; } = "Nightly"; // "Nightly" or "Hourly"

    [Display(Name = "Nightly Rate (MMK)")]
    [Range(0, 100000000, ErrorMessage = "Nightly rate must be a non-negative number.")]
    public decimal? NightlyRate { get; set; }

    [Display(Name = "Hourly Rate (MMK)")]
    [Range(0, 100000000, ErrorMessage = "Hourly rate must be a non-negative number.")]
    public decimal? HourlyRate { get; set; }

    [Display(Name = "Standard Check-in Time")]
    public string CheckInTimeString { get; set; } = "14:00";

    [Display(Name = "Standard Check-out Time")]
    public string CheckOutTimeString { get; set; } = "12:00";

    [Display(Name = "Active Status")]
    public bool Status { get; set; } = true;

    // Time Slots configured for this price schedule
    public List<RoomPriceSlotItemViewModel> Slots { get; set; } = new();

    // Dropdown list for Room Types
    public List<SelectListItem> RoomTypeList { get; set; } = new();
}

public class RoomPriceSlotItemViewModel
{
    public int RoomPriceDetailId { get; set; }

    [StringLength(100)]
    [Display(Name = "Slot Name")]
    public string? SlotName { get; set; }

    [Required]
    [Display(Name = "Start Time")]
    public string StartTimeString { get; set; } = "09:00";

    [Required]
    [Display(Name = "End Time")]
    public string EndTimeString { get; set; } = "12:00";

    [Display(Name = "Duration (Hours)")]
    public int? DurationHours { get; set; }

    [Required(ErrorMessage = "Slot price is required.")]
    [Range(0.01, 100000000, ErrorMessage = "Slot price must be greater than 0.")]
    [Display(Name = "Slot Price (MMK)")]
    public decimal Price { get; set; }

    [Display(Name = "Status")]
    public bool Status { get; set; } = true;
}
