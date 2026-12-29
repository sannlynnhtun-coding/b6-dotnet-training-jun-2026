using System.ComponentModel.DataAnnotations;

namespace HotelBookingMvc.Web.ViewModels;

public class PublicBookingViewModel
{
    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your phone number.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(50)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Range(1, int.MaxValue)]
    public int RoomId { get; set; }

    [Required]
    public DateTime CheckInDateTime { get; set; }

    [Required]
    public DateTime CheckOutDateTime { get; set; }

    [Range(0, 10, ErrorMessage = "Extra beds must be between 0 and 10.")]
    public int ExtraBedQty { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }
}
