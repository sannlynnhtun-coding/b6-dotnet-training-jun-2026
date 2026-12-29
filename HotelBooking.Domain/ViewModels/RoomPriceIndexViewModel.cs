using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelBookingMvc.Web.ViewModels;

public class RoomPriceIndexViewModel
{
    public List<RoomPriceListItemViewModel> Prices { get; set; } = new();

    // Filters
    public int? FilterRoomTypeId { get; set; }
    public string? FilterPricingType { get; set; } // "All", "Nightly", "Hourly"
    public string? FilterEffectiveDate { get; set; }
    public string? FilterStatus { get; set; } // "All", "Active", "Inactive"

    // Statistics / Counts
    public int TotalCount { get; set; }
    public int NightlyCount { get; set; }
    public int HourlyCount { get; set; }
    public int ActiveCount { get; set; }

    // Dropdown lists
    public List<SelectListItem> RoomTypeList { get; set; } = new();
}

public class RoomPriceListItemViewModel
{
    public int RoomPriceId { get; set; }
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string PriceName { get; set; } = string.Empty;
    public string PricingType { get; set; } = "Nightly";
    public DateOnly EffectiveDate { get; set; }
    public decimal? NightlyRate { get; set; }
    public decimal? HourlyRate { get; set; }
    public TimeOnly? CheckInTime { get; set; }
    public TimeOnly? CheckOutTime { get; set; }
    public bool Status { get; set; }
    public int SlotCount { get; set; }
    public List<string> SlotSummaries { get; set; } = new();
}
