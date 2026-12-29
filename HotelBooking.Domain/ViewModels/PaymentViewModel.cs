
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HotelBookingMvc.Web.ViewModels;

public class PaymentViewModel
{
    public int PaymentId { get; set; }

    [Required]
    public int BookingId { get; set; }

    public string? BookingNo { get; set; }

    public string? CustomerName { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public decimal RemainingAmount { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public string? PaymentMethod { get; set; }

    public string? PaymentStatus { get; set; }

    public DateTime PaymentDate { get; set; }

    public int? BankingId { get; set; }
    public string? BankName { get; set; }

    public string? ReferenceNo { get; set; }

    public string? Remarks { get; set; }
    public string? VoucherImagePath { get; set; }
    public string? VerificationNotes { get; set; }
    public DateTime? VerifiedDate { get; set; }
    public string? VerifiedBy { get; set; }

    public List<SelectListItem> Bookings { get; set; } = new();

    public List<SelectListItem> Banks { get; set; } = new();
}
