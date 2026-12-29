using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingMvc.Web.Services;

public class Payment_Service
{
    private readonly AppDbContext _db;

    public Payment_Service(AppDbContext db)
    {
        _db = db;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helper – approved Guest Request additional charges for a booking.
    // Only Approved / In Progress / Completed requests count toward the total.
    // ─────────────────────────────────────────────────────────────────────────
    private async Task<decimal> GetApprovedGuestRequestTotalAsync(int bookingId)
    {
        return await _db.TblGuestRequests
            .Where(r => r.BookingId == bookingId &&
                        (r.Status == "Approved" || r.Status == "In Progress" || r.Status == "Completed"))
            .SumAsync(r => (decimal?)r.TotalAmount) ?? 0m;
    }

    // Get all payments
    public async Task<List<PaymentViewModel>> GetPaymentsAsync()
    {
        var rawPayments = await _db.TblPayments
            .Include(p => p.Booking)
                .ThenInclude(b => b!.Customer)
            .Include(p => p.Booking)
                .ThenInclude(b => b!.TblBookingDetails)
            .Include(p => p.Booking)
                .ThenInclude(b => b!.TblBookingServices)
            .Include(p => p.Banking)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();

        var payments = new List<PaymentViewModel>();

        foreach (var payment in rawPayments)
        {
            decimal roomTotal     = payment.Booking?.TblBookingDetails.Sum(d => d.TotalRoomPrice) ?? 0m;
            // Only initial (non-guest-request) services
            decimal servicesTotal = payment.Booking?.TblBookingServices
                                        .Where(s => s.GuestRequestId == null)
                                        .Sum(s => s.TotalAmount) ?? 0m;
            // Approved guest request charges
            decimal guestReqTotal = await GetApprovedGuestRequestTotalAsync(payment.BookingId);

            decimal totalAmount = roomTotal + servicesTotal + guestReqTotal;
            decimal paidAmount  = await GetPaidAmountAsync(payment.BookingId);

            payments.Add(new PaymentViewModel
            {
                PaymentId     = payment.PaymentId,
                BookingId     = payment.BookingId,
                BookingNo     = payment.Booking?.BookingNo ?? "-",
                CustomerName  = payment.Booking?.Customer?.Name ?? "Unknown",
                TotalAmount   = totalAmount,
                PaidAmount    = paidAmount,
                RemainingAmount = totalAmount - paidAmount < 0 ? 0 : totalAmount - paidAmount,
                Amount        = payment.Amount,
                PaymentMethod = payment.PaymentMethod,
                PaymentStatus = payment.PaymentStatus,
                PaymentDate   = payment.PaymentDate,
                BankingId     = payment.BankingId,
                BankName      = payment.Banking != null ? $"{payment.Banking.BankName} ({payment.Banking.AccountNumber})" : "-",
                ReferenceNo   = payment.ReferenceNo,
                Remarks       = payment.Remarks,
                VoucherImagePath = payment.VoucherImagePath,
                VerificationNotes = payment.VerificationNotes,
                VerifiedDate    = payment.VerifiedDate,
                VerifiedBy      = payment.VerifiedBy
            });
        }

        return payments;
    }

    // Get payment by ID
    public async Task<TblPayment?> GetPaymentByIdAsync(int id)
    {
        return await _db.TblPayments
            .Include(p => p.Booking)
                .ThenInclude(b => b!.Customer)
            .Include(p => p.Banking)
            .FirstOrDefaultAsync(x => x.PaymentId == id);
    }

    // Get active bank accounts
    public async Task<List<TblBanking>> GetActiveBanksAsync()
    {
        return await _db.TblBankings
            .Where(b => b.Status)
            .OrderBy(b => b.BankName)
            .ToListAsync();
    }

    // Get bookings available for payment
    public async Task<List<TblBooking>> GetPaymentBookingsAsync()
    {
        return await _db.TblBookings
            .Include(x => x.Customer)
            .Include(x => x.TblBookingDetails)
            .Include(x => x.TblBookingServices)
            .Where(x => x.Status != "Cancelled")
            .OrderByDescending(x => x.BookingDate)
            .ToListAsync();
    }

    // Get booking information
    public async Task<TblBooking?> GetBookingAsync(int bookingId)
    {
        return await _db.TblBookings
            .Include(x => x.Customer)
            .Include(x => x.TblBookingDetails)
            .Include(x => x.TblBookingServices)
            .FirstOrDefaultAsync(x => x.BookingId == bookingId);
    }

    // Get total booking amount (rooms + initial services + approved guest requests)
    public async Task<decimal> GetBookingTotalAmountAsync(int bookingId)
    {
        var booking = await GetBookingAsync(bookingId);
        if (booking == null) return 0m;

        decimal roomTotal     = booking.TblBookingDetails.Sum(d => d.TotalRoomPrice);
        decimal servicesTotal = booking.TblBookingServices
            .Where(s => s.GuestRequestId == null)
            .Sum(s => s.TotalAmount);
        decimal guestReqTotal = await GetApprovedGuestRequestTotalAsync(bookingId);

        return roomTotal + servicesTotal + guestReqTotal;
    }

    // Get customer
    public async Task<TblCustomer?> GetCustomerAsync(int customerId)
    {
        return await _db.TblCustomers
            .FirstOrDefaultAsync(x => x.CustomerId == customerId);
    }

    // Get total paid amount for booking
    public async Task<decimal> GetPaidAmountAsync(int bookingId)
    {
        return await _db.TblPayments
            .Where(x => x.BookingId == bookingId && x.PaymentStatus != "Refunded")
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;
    }

    // Get remaining balance
    public async Task<decimal> GetRemainingAmountAsync(int bookingId)
    {
        decimal total    = await GetBookingTotalAmountAsync(bookingId);
        decimal paid     = await GetPaidAmountAsync(bookingId);
        decimal remaining = total - paid;
        return remaining < 0 ? 0 : remaining;
    }

    // Create payment
    public async Task<(bool Success, string Message)> CreatePaymentAsync(PaymentViewModel model)
    {
        try
        {
            var booking = await GetBookingAsync(model.BookingId);
            if (booking == null)
                return (false, "Booking not found.");

            if (booking.Status == "Cancelled")
                return (false, "Payment cannot be added to a cancelled booking.");

            if (model.Amount <= 0)
                return (false, "Payment amount must be greater than 0.");

            decimal roomTotal     = booking.TblBookingDetails.Sum(d => d.TotalRoomPrice);
            decimal servicesTotal = booking.TblBookingServices
                .Where(s => s.GuestRequestId == null)
                .Sum(s => s.TotalAmount);
            decimal guestReqTotal = await GetApprovedGuestRequestTotalAsync(model.BookingId);

            decimal total     = roomTotal + servicesTotal + guestReqTotal;
            decimal paidAmount = await GetPaidAmountAsync(model.BookingId);
            decimal remaining  = total - paidAmount;

            if (remaining <= 0)
                return (false, "This booking has already been fully paid.");

            if (model.Amount > remaining)
                return (false, $"Payment amount cannot exceed the remaining balance of {remaining:N2} MMK.");

            var payment = new TblPayment
            {
                BookingId     = model.BookingId,
                PaymentDate   = DateTime.Now,
                Amount        = model.Amount,
                PaymentMethod = model.PaymentMethod ?? "Cash",
                PaymentStatus = model.Amount >= remaining ? "Paid" : "Partial",
                BankingId     = model.BankingId > 0 ? model.BankingId : null,
                ReferenceNo   = model.ReferenceNo,
                Remarks       = model.Remarks
            };

            _db.TblPayments.Add(payment);
            await _db.SaveChangesAsync();

            return (true, payment.PaymentStatus == "Paid"
                ? "Payment completed successfully."
                : "Partial payment recorded successfully.");
        }
        catch (Exception ex)
        {
            return (false, $"Unable to save payment: {ex.Message}");
        }
    }

    // Get booking payment summary
    public async Task<PaymentViewModel?> GetBookingPaymentSummaryAsync(int bookingId)
    {
        var booking = await GetBookingAsync(bookingId);
        if (booking == null)
            return null;

        var customer = await GetCustomerAsync(booking.CustomerId);

        decimal roomTotal     = booking.TblBookingDetails.Sum(d => d.TotalRoomPrice);
        decimal servicesTotal = booking.TblBookingServices
            .Where(s => s.GuestRequestId == null)
            .Sum(s => s.TotalAmount);
        decimal guestReqTotal = await GetApprovedGuestRequestTotalAsync(bookingId);

        decimal total     = roomTotal + servicesTotal + guestReqTotal;
        decimal paid      = await GetPaidAmountAsync(bookingId);
        decimal remaining = total - paid;
        if (remaining < 0) remaining = 0;

        return new PaymentViewModel
        {
            BookingId       = booking.BookingId,
            BookingNo       = booking.BookingNo ?? "-",
            CustomerName    = customer?.Name ?? "Unknown",
            TotalAmount     = total,
            PaidAmount      = paid,
            RemainingAmount = remaining
        };
    }

    // Verify online payment slip
    public async Task<(bool Success, string Message)> VerifyPaymentAsync(int paymentId, string verifiedBy)
    {
        try
        {
            var payment = await _db.TblPayments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.PaymentId == paymentId);

            if (payment == null)
                return (false, "Payment record not found.");

            payment.PaymentStatus = "Paid";
            payment.VerifiedDate = DateTime.Now;
            payment.VerifiedBy = verifiedBy;

            // Confirm the booking if pending
            if (payment.Booking != null && (payment.Booking.Status == "Pending" || string.IsNullOrEmpty(payment.Booking.Status)))
            {
                payment.Booking.Status = "Confirmed";
            }

            await _db.SaveChangesAsync();
            return (true, "Payment verified successfully. Booking confirmed.");
        }
        catch (Exception ex)
        {
            return (false, $"Error verifying payment: {ex.Message}");
        }
    }

    // Reject online payment slip
    public async Task<(bool Success, string Message)> RejectPaymentAsync(int paymentId, string rejectedBy, string reason)
    {
        try
        {
            var payment = await _db.TblPayments.FindAsync(paymentId);
            if (payment == null)
                return (false, "Payment record not found.");

            payment.PaymentStatus = "Rejected";
            payment.VerifiedDate = DateTime.Now;
            payment.VerifiedBy = rejectedBy;
            payment.VerificationNotes = reason;

            await _db.SaveChangesAsync();
            return (true, "Payment rejected. Customer will be notified to re-submit.");
        }
        catch (Exception ex)
        {
            return (false, $"Error rejecting payment: {ex.Message}");
        }
    }
}