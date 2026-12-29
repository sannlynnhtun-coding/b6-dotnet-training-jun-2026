using System;

namespace HotelBookingMvc.Web.ViewModels;

public class BookingServiceSelectionViewModel
{
    public int? ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public string? CustomServiceName { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal Qty { get; set; } = 1;

    public string? Notes { get; set; }

    public DateTime? ServiceDate { get; set; }

    public decimal Subtotal => Math.Max(0, Qty) * Math.Max(0, UnitPrice);
}
