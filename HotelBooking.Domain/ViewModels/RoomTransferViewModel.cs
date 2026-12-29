using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelBookingMvc.Web.ViewModels;

public class RoomTransferViewModel
{
    public int RoomTransferId { get; set; }

    [Required(ErrorMessage = "Please select an active booking stay.")]
    [Display(Name = "Booking Stay")]
    public int BookingDetailId { get; set; }

    public string BookingNo { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    [Display(Name = "Current Room")]
    public int FromRoomId { get; set; }

    public string FromRoomNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select the target room to transfer to.")]
    [Display(Name = "New Room")]
    public int ToRoomId { get; set; }

    [Required(ErrorMessage = "Please provide a reason for the transfer.")]
    [StringLength(300)]
    [Display(Name = "Reason for Transfer")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Remarks { get; set; }

    public DateTime TransferDate { get; set; }

    public List<SelectListItem> ActiveStays { get; set; } = new();

    public List<SelectListItem> AvailableRooms { get; set; } = new();
}

public class RoomTransferListItemViewModel
{
    public int RoomTransferId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string FromRoomNo { get; set; } = string.Empty;
    public string ToRoomNo { get; set; } = string.Empty;
    public DateTime TransferDate { get; set; }
    public string? Reason { get; set; }
    public string? Remarks { get; set; }
}
