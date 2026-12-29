using System;
using System.Collections.Generic;

namespace Hotelbooking.Database.DTOs;

// ── Rooms & Types DTOs ──────────────────────────────────────────

public class PublicRoomDto
{
    public int RoomId { get; set; }
    public string RoomNo { get; set; } = string.Empty;
    public string RoomNumber => RoomNo;
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public int MaxGuest { get; set; }
    public int MaxGuests => MaxGuest;
    public string? Description { get; set; }
    public decimal NightlyRate { get; set; }
    public decimal HourlyRate { get; set; }
    public decimal ExtraBedRate { get; set; }
    public decimal ExtraBedPrice => ExtraBedRate;
    public bool IsExtraBedAllowed => ExtraBedRate > 0;
    public string BedType { get; set; } = "King Bed";
    public string RoomSize { get; set; } = "38 m²";
    public string? ImageUrl { get; set; }
    public List<string> Amenities { get; set; } = new();
    public bool IsAvailable { get; set; } = true;
}

public class PublicRoomTypeDto
{
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int MaxGuest { get; set; }
    public decimal StartingNightlyRate { get; set; }
    public decimal StartingHourlyRate { get; set; }
    public string? ImageUrl { get; set; }
    public int AvailableRoomsCount { get; set; }
    public List<string> Features { get; set; } = new();
}

public class PublicServiceDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? CategoryName { get; set; }
    public string? ImageUrl { get; set; }
}

public class PublicBankingDto
{
    public int BankingId { get; set; }
    public string BankName { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountHolderName => AccountName;
    public string AccountNumber { get; set; } = string.Empty;
    public string? QrImagePath { get; set; }
    public bool Status { get; set; }
}

// ── Price Calculation DTOs ─────────────────────────────────────

public class PriceCalculationRequestDto
{
    public int RoomId { get; set; }
    public DateTime CheckInDateTime { get; set; }
    public DateTime CheckOutDateTime { get; set; }
    public string PricingMode { get; set; } = "Nightly"; // "Nightly" | "Hourly"
    public int ExtraBedQty { get; set; } = 0;

    public bool HasEarlyCheckIn { get; set; }
    public DateTime? ActualCheckInDateTime { get; set; }
    public decimal EarlyCheckInCharge { get; set; }

    public bool HasLateCheckOut { get; set; }
    public DateTime? ActualCheckOutDateTime { get; set; }
    public decimal LateCheckOutCharge { get; set; }

    public List<SelectedServiceItemDto> Services { get; set; } = new();
}

public class SelectedServiceItemDto
{
    public int? ServiceId { get; set; }
    public string? CustomServiceName { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Qty { get; set; } = 1;
    public string? Notes { get; set; }
}

public class PriceCalculationResultDto
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public decimal RoomRate { get; set; }
    public decimal BillableUnits { get; set; }
    public string UnitsLabel { get; set; } = "Nights";
    public decimal RoomSubtotal { get; set; }
    public decimal ExtraBedRate { get; set; }
    public decimal ExtraBedSubtotal { get; set; }
    public decimal EarlyCheckInCharge { get; set; }
    public decimal LateCheckOutCharge { get; set; }
    public decimal ServicesSubtotal { get; set; }
    public decimal GrandTotal { get; set; }
}

// ── Booking Creation DTOs ──────────────────────────────────────

public class CreatePublicBookingDto
{
    public int? CustomerId { get; set; } // If authenticated

    // Customer details (required if not logged in or to update)
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Nrc { get; set; }

    public int RoomId { get; set; }
    public DateTime CheckInDateTime { get; set; }
    public DateTime CheckOutDateTime { get; set; }
    public string PricingMode { get; set; } = "Nightly";
    public int ExtraBedQty { get; set; } = 0;

    // Early Check-In
    public bool HasEarlyCheckIn { get; set; }
    public DateTime? ActualCheckInDateTime { get; set; }
    public decimal EarlyCheckInCharge { get; set; }
    public string? EarlyCheckInRemarks { get; set; }

    // Late Check-Out
    public bool HasLateCheckOut { get; set; }
    public DateTime? ActualCheckOutDateTime { get; set; }
    public decimal LateCheckOutCharge { get; set; }
    public string? LateCheckOutRemarks { get; set; }

    public List<SelectedServiceItemDto> Services { get; set; } = new();

    // Payment Info
    public string PaymentMethod { get; set; } = "Cash"; // "Cash" | "KBZPay" | "BankTransfer"
    public int? BankingId { get; set; }
    public string? ReferenceNo { get; set; }
    public string? VoucherBase64 { get; set; }
    public string? VoucherFileName { get; set; }

    public string? Remarks { get; set; }
}

public class BookingCreationResponseDto
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int BookingId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Unpaid";
}

// ── Customer Auth DTOs ──────────────────────────────────────────

public class CustomerRegisterRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CustomerLoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CustomerAuthResponseDto
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int CustomerId { get; set; }
    public int CustomerAccountId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? CustomerCode { get; set; }
    public string? Token { get; set; }
}

public class CustomerProfileDto
{
    public int CustomerId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Nrc { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime AccountCreatedAt => CreatedDate;
    public int TotalBookings { get; set; } = 0;
}

// ── Booking Summary & Voucher DTOs ──────────────────────────────

public class CustomerBookingItemDto
{
    public int BookingId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public DateTime CheckInDateTime { get; set; }
    public DateTime CheckOutDateTime { get; set; }
    public string PricingMode { get; set; } = "Nightly";
    public decimal BillableUnits { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string? VoucherImagePath { get; set; }
}

public class BookingVoucherDetailDto
{
    public int BookingId { get; set; }
    public string BookingNo { get; set; } = string.Empty;
    public DateTime BookingDate { get; set; }
    public string Status { get; set; } = "Pending";
    public string PaymentStatus { get; set; } = "Unpaid";
    public string? PaymentMethod { get; set; }

    // Guest Info
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerAddress { get; set; }

    // Room Info
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public DateTime CheckInDateTime { get; set; }
    public DateTime CheckOutDateTime { get; set; }
    public string PricingMode { get; set; } = "Nightly";
    public decimal BillableUnits { get; set; }
    public decimal RoomRate { get; set; }
    public decimal RoomSubtotal { get; set; }

    // Extra bed
    public int ExtraBedQty { get; set; }
    public decimal ExtraBedPrice { get; set; }
    public decimal ExtraBedSubtotal { get; set; }

    // Adjustments
    public decimal EarlyCheckInCharge { get; set; }
    public string? EarlyCheckInRemarks { get; set; }
    public decimal LateCheckOutCharge { get; set; }
    public string? LateCheckOutRemarks { get; set; }

    // Additional Services
    public decimal ServicesSubtotal { get; set; }
    public List<VoucherServiceItemDto> Services { get; set; } = new();

    // Totals
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal BalanceRemaining { get; set; }

    public string? Remarks { get; set; }
    public DateTime VoucherGeneratedAt { get; set; } = DateTime.Now;
}

public class VoucherServiceItemDto
{
    public string ServiceName { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public string? Notes { get; set; }
}

