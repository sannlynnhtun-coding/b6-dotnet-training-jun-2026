using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Services;

public class Booking_Service(AppDbContext db)
{
    // ─────────────────────────────────────────────
    // Read helpers
    // ─────────────────────────────────────────────

    public async Task<List<TblBooking>> GetBookingsAsync()
    {
        return await db.TblBookings
            .Include(x => x.Customer)
            .Include(x => x.TblBookingDetails)
                .ThenInclude(d => d.Room)
            .Include(x => x.TblBookingServices)
                .ThenInclude(s => s.Service)
            .Include(x => x.TblServiceTokens)
            .OrderByDescending(x => x.BookingId)
            .ToListAsync();
    }

    public async Task<TblBooking?> GetBookingByIdAsync(int id)
    {
        return await db.TblBookings
            .Include(x => x.Customer)
            .Include(x => x.TblBookingDetails)
                .ThenInclude(d => d.Room)
                    .ThenInclude(r => r!.RoomType)
            .Include(x => x.TblBookingServices)
                .ThenInclude(s => s.Service)
            .Include(x => x.TblPayments)
            .Include(x => x.TblServiceTokens)
            .FirstOrDefaultAsync(x => x.BookingId == id);
    }

    public async Task<List<TblCustomer>> GetCustomersAsync()
    {
        return await db.TblCustomers
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<List<TblService>> GetActiveServicesAsync()
    {
        return await db.TblServices
            .Where(s => s.Status)
            .OrderBy(s => s.ServiceName)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<TblRoom?> GetRoomByIdAsync(int id)
    {
        return await db.TblRooms
            .Include(r => r.Floor)
            .Include(r => r.RoomType)
            .Include(r => r.Status)
            .FirstOrDefaultAsync(x => x.RoomId == id);
    }

    public async Task<TblRoomType?> GetRoomTypeByIdAsync(int id)
    {
        return await db.TblRoomTypes
            .FirstOrDefaultAsync(x => x.RoomTypeId == id);
    }

    // ─────────────────────────────────────────────
    // Availability
    // ─────────────────────────────────────────────

    public async Task<List<TblRoom>> GetAvailableRoomsAsync(
        DateTime checkIn,
        DateTime checkOut)
    {
        if (checkOut <= checkIn)
            return [];

        var bookedRoomIds = await db.TblBookingDetails
            .Where(detail =>
                detail.Booking != null &&
                detail.Booking.Status != "Cancelled" &&
                detail.CheckInDateTime < checkOut &&
                detail.CheckOutDateTime > checkIn)
            .Select(detail => detail.RoomId)
            .Distinct()
            .ToListAsync();

        return await db.TblRooms
            .Include(r => r.Floor)
            .Include(r => r.RoomType)
            .Include(r => r.Status)
            .Where(room =>
                (room.Status == null ||
                 room.Status.StatusName != "Maintenance") &&
                !bookedRoomIds.Contains(room.RoomId))
            .OrderBy(room => room.RoomNo)
            .ToListAsync();
    }

    // ─────────────────────────────────────────────
    // Pricing lookups (server-authoritative) — TASK 3
    // ─────────────────────────────────────────────

    /// <summary>
    /// Returns the active price master for a room type on the given date.
    /// Supports exact matching for PricingType (Nightly or Hourly) with fallback.
    /// </summary>
    public async Task<TblRoomPrice?> GetActivePriceMasterAsync(
        int roomTypeId,
        DateOnly effectiveDate,
        string? pricingMode = null)
    {
        var query = db.TblRoomPrices
            .Include(p => p.TblRoomPriceDetails)
            .Where(p =>
                p.RoomTypeId == roomTypeId &&
                p.Status &&
                p.EffectiveDate <= effectiveDate);

        if (!string.IsNullOrEmpty(pricingMode))
        {
            // Exact mode match or schedule where the specific rate is defined
            var matched = await query
                .Where(p => p.PricingType == pricingMode || 
                           (pricingMode == "Nightly" && p.NightlyRate > 0) ||
                           (pricingMode == "Hourly" && p.HourlyRate > 0))
                .OrderByDescending(p => p.EffectiveDate)
                .FirstOrDefaultAsync();

            if (matched != null)
                return matched;
        }

        return await query
            .OrderByDescending(p => p.EffectiveDate)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Returns the standard nightly rate for the room on the given date.
    /// Prefers the configured NightlyRate on TblRoomPrice, or falls back to active detail slots.
    /// Returns null when no active pricing is configured.
    /// </summary>
    public async Task<decimal?> GetNightlyRateAsync(
        int roomId,
        DateOnly effectiveDate)
    {
        var room = await db.TblRooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RoomId == roomId);

        if (room == null)
            return null;

        var master = await GetActivePriceMasterAsync(room.RoomTypeId, effectiveDate, "Nightly");
        if (master == null)
            return null;

        // 1. Direct NightlyRate on price master
        if (master.NightlyRate.HasValue && master.NightlyRate.Value > 0)
            return master.NightlyRate.Value;

        // 2. Active detail slots
        var activePrices = master.TblRoomPriceDetails
            .Where(d => d.Status && d.Price > 0)
            .Select(d => d.Price)
            .ToList();

        if (activePrices.Count > 0)
            return activePrices.Min();

        return null;
    }

    /// <summary>
    /// Returns the hourly rate for the room on the given date.
    /// Returns null when no active hourly pricing is configured.
    /// </summary>
    public async Task<decimal?> GetHourlyRateAsync(
        int roomId,
        DateOnly effectiveDate)
    {
        var room = await db.TblRooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RoomId == roomId);

        if (room == null)
            return null;

        var master = await GetActivePriceMasterAsync(room.RoomTypeId, effectiveDate, "Hourly");
        if (master == null)
            return null;

        // 1. Direct HourlyRate on price master
        if (master.HourlyRate.HasValue && master.HourlyRate.Value > 0)
            return master.HourlyRate.Value;

        // 2. Active detail slots
        var activePrices = master.TblRoomPriceDetails
            .Where(d => d.Status && d.Price > 0)
            .Select(d => d.Price)
            .ToList();

        if (activePrices.Count > 0)
            return activePrices.Min();

        return null;
    }

    /// <summary>
    /// Returns the active extra-bed rate for the given room type on the given date.
    /// </summary>
    public async Task<decimal?> GetExtraBedPriceAsync(
        int roomTypeId,
        DateOnly effectiveDate)
    {
        return await db.TblExtraBedPrices
            .Where(x =>
                x.RoomTypeId == roomTypeId &&
                x.Status &&
                x.EffectiveDate <= effectiveDate)
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => (decimal?)x.Price)
            .FirstOrDefaultAsync();
    }

    // ─────────────────────────────────────────────
    // Billing-unit calculation (pure, no DB calls)
    // ─────────────────────────────────────────────

    public static decimal CalcBillableNights(DateTime checkIn, DateTime checkOut)
    {
        int days = (checkOut.Date - checkIn.Date).Days;
        return Math.Max(1, days);
    }

    public static decimal CalcBillableHours(DateTime checkIn, DateTime checkOut)
    {
        double totalHours = (checkOut - checkIn).TotalHours;
        return Math.Max(1, (decimal)Math.Ceiling(totalHours));
    }

    // ─────────────────────────────────────────────
    // Comprehensive Room Pricing Breakdown (AJAX)
    // ─────────────────────────────────────────────
    public async Task<(bool Success, string? ErrorMessage, decimal Rate, decimal BillableUnits, decimal RoomTotal, decimal ExtraBedRate, decimal ExtraBedTotal)> GetRoomPricingBreakdownAsync(
        int roomId,
        DateTime checkIn,
        DateTime checkOut,
        string pricingMode,
        int extraBedQty)
    {
        if (checkOut <= checkIn)
            return (false, "Check-out time must be after check-in time.", 0, 0, 0, 0, 0);

        var room = await db.TblRooms
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RoomId == roomId);

        if (room == null)
            return (false, "Selected room was not found.", 0, 0, 0, 0, 0);

        DateOnly date = DateOnly.FromDateTime(checkIn);
        decimal rate = 0m;
        decimal units = 0m;

        if (pricingMode == "Nightly")
        {
            units = CalcBillableNights(checkIn, checkOut);
            var nightlyRate = await GetNightlyRateAsync(roomId, date);
            if (!nightlyRate.HasValue || nightlyRate.Value <= 0)
                return (false, $"No active nightly rate configured for this room type on {date:yyyy-MM-dd}.", 0, units, 0, 0, 0);
            rate = nightlyRate.Value;
        }
        else // Hourly
        {
            units = CalcBillableHours(checkIn, checkOut);
            var hourlyRate = await GetHourlyRateAsync(roomId, date);
            if (!hourlyRate.HasValue || hourlyRate.Value <= 0)
                return (false, $"No active hourly rate configured for this room type on {date:yyyy-MM-dd}.", 0, units, 0, 0, 0);
            rate = hourlyRate.Value;
        }

        decimal roomTotal = rate * units;
        decimal bedRate = 0m;
        if (extraBedQty > 0)
        {
            var bedPrice = await GetExtraBedPriceAsync(room.RoomTypeId, date);
            bedRate = bedPrice ?? 0m;
        }
        decimal extraBedTotal = bedRate * Math.Max(0, extraBedQty) * units;

        return (true, null, rate, units, roomTotal, bedRate, extraBedTotal);
    }

    // ─────────────────────────────────────────────
    // Create booking (transactional, server-authoritative)
    // ─────────────────────────────────────────────

    public async Task<string?> CreateBookingAsync(BookingCreateViewModel model)
    {
        // --- Basic date validation ---
        if (model.CheckOutDateTime <= model.CheckInDateTime)
            return "Check-out date/time must be after check-in date/time.";

        if (model.ExtraBedQty < 0)
            return "Extra bed quantity cannot be negative.";

        if (model.PricingMode != "Nightly" && model.PricingMode != "Hourly")
            return "Pricing mode must be Nightly or Hourly.";

        if (model.RoomId <= 0)
            return "Please select a room.";

        if (model.CustomerId <= 0)
            return "Please select a customer.";

        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            // Validate customer exists and is active (Task 1)
            var customer = await db.TblCustomers
                .Include(c => c.CustomerAccount)
                .FirstOrDefaultAsync(c => c.CustomerId == model.CustomerId);

            if (customer == null)
                return "The selected customer does not exist.";

            if (!customer.IsActive || (customer.CustomerAccount != null && !customer.CustomerAccount.IsActive))
                return "The selected customer account is inactive and cannot create new bookings. Please reactivate the customer.";

            // Validate room
            var room = await db.TblRooms
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RoomId == model.RoomId);

            if (room == null)
                return "The selected room does not exist.";

            // Check maintenance
            bool isUnderMaintenance = await db.TblRooms
                .Where(r => r.RoomId == model.RoomId)
                .Join(db.TblRoomStatuses,
                      r => r.StatusId,
                      s => s.StatusId,
                      (r, s) => s.StatusName)
                .AnyAsync(statusName => statusName == "Maintenance");

            if (isUnderMaintenance)
                return $"Room {room.RoomNo} is under maintenance and cannot be booked.";

            // Effective check-in and check-out for overlap calculation (Task 4)
            DateTime effectiveStart = (model.HasEarlyCheckIn && model.ActualCheckInDateTime.HasValue && model.ActualCheckInDateTime.Value < model.CheckInDateTime)
                ? model.ActualCheckInDateTime.Value
                : model.CheckInDateTime;

            DateTime effectiveEnd = (model.HasLateCheckOut && model.ActualCheckOutDateTime.HasValue && model.ActualCheckOutDateTime.Value > model.CheckOutDateTime)
                ? model.ActualCheckOutDateTime.Value
                : model.CheckOutDateTime;

            // Overlap check
            bool alreadyBooked = await db.TblBookingDetails
                .AnyAsync(detail =>
                    detail.RoomId == model.RoomId &&
                    detail.Booking != null &&
                    detail.Booking.Status != "Cancelled" &&
                    detail.Booking.Status != "CheckedOut" &&
                    detail.CheckInDateTime < effectiveEnd &&
                    detail.CheckOutDateTime > effectiveStart);

            if (alreadyBooked)
                return $"Room {room.RoomNo} is already booked for the selected date/time range.";

            // --- Server-side price lookup (Task 3) ---
            DateOnly checkInDate = DateOnly.FromDateTime(model.CheckInDateTime);
            decimal billableUnits;
            decimal roomRate;

            if (model.PricingMode == "Nightly")
            {
                billableUnits = CalcBillableNights(model.CheckInDateTime, model.CheckOutDateTime);

                decimal? nightlyRate = await GetNightlyRateAsync(model.RoomId, checkInDate);
                if (nightlyRate == null || nightlyRate <= 0)
                    return $"No active nightly rate is configured for room {room.RoomNo}'s room type on {checkInDate:yyyy-MM-dd}. Please configure room pricing.";

                roomRate = nightlyRate.Value;
            }
            else // Hourly
            {
                billableUnits = CalcBillableHours(model.CheckInDateTime, model.CheckOutDateTime);

                decimal? hourlyRate = await GetHourlyRateAsync(model.RoomId, checkInDate);
                if (hourlyRate == null || hourlyRate <= 0)
                    return $"No active hourly rate is configured for room {room.RoomNo}'s room type on {checkInDate:yyyy-MM-dd}. Please set an Hourly Rate in Room Pricing.";

                roomRate = hourlyRate.Value;
            }

            // --- Extra-bed price lookup ---
            decimal extraBedRate = 0m;
            if (model.ExtraBedQty > 0)
            {
                decimal? savedExtraBedPrice = await GetExtraBedPriceAsync(room.RoomTypeId, checkInDate);
                if (savedExtraBedPrice == null)
                    return $"No extra-bed price is configured for this room type on {checkInDate:yyyy-MM-dd}. Either add an extra-bed price or set quantity to 0.";
                if (savedExtraBedPrice < 0)
                    return "The extra-bed price is invalid.";

                extraBedRate = savedExtraBedPrice.Value;
            }

            // --- Early Check-In & Late Check-Out (Task 4) ---
            decimal earlyCheckInCharge = model.HasEarlyCheckIn ? Math.Max(0, model.EarlyCheckInCharge) : 0m;
            decimal lateCheckOutCharge = model.HasLateCheckOut ? Math.Max(0, model.LateCheckOutCharge) : 0m;

            // --- Validate custom services (Task 2) ---
            var selectedServices = (model.Services ?? new())
                .Where(s => s.Qty > 0)
                .ToList();

            foreach (var s in selectedServices)
            {
                if (s.UnitPrice < 0)
                    return "Service unit price cannot be negative.";
            }

            // --- Calculate base totals ---
            decimal roomSubtotal     = roomRate * billableUnits;
            decimal extraBedSubtotal = model.ExtraBedQty * extraBedRate * billableUnits;
            decimal totalRoomPrice   = roomSubtotal + extraBedSubtotal + earlyCheckInCharge + lateCheckOutCharge;

            string bookingNo =
                $"BK-{DateTime.Now:yyyyMMdd}-" +
                Guid.NewGuid().ToString("N")[..4].ToUpper();

            // --- Persist TblBooking ---
            var booking = new TblBooking
            {
                BookingNo     = bookingNo,
                CustomerId    = model.CustomerId,
                BookingDate   = DateTime.Now,
                Status        = "Pending",
                BookingSource = model.BookingSource ?? "WalkIn",
                Remarks       = model.Remarks,
                CreatedDate   = DateTime.Now
            };

            db.TblBookings.Add(booking);
            await db.SaveChangesAsync();

            // Default standard times if not provided
            DateTime stdIn = model.StandardCheckInDateTime ?? new DateTime(model.CheckInDateTime.Year, model.CheckInDateTime.Month, model.CheckInDateTime.Day, 14, 0, 0);
            DateTime stdOut = model.StandardCheckOutDateTime ?? new DateTime(model.CheckOutDateTime.Year, model.CheckOutDateTime.Month, model.CheckOutDateTime.Day, 12, 0, 0);

            // --- Persist TblBookingDetail ---
            var detail = new TblBookingDetail
            {
                BookingId        = booking.BookingId,
                RoomId           = model.RoomId,
                CheckInDateTime  = effectiveStart,
                CheckOutDateTime = effectiveEnd,
                PricingMode      = model.PricingMode,
                BillableUnits    = billableUnits,
                RoomPrice        = roomRate,
                ExtraBedQty      = model.ExtraBedQty,
                ExtraBedPrice    = extraBedRate,
                TotalRoomPrice   = totalRoomPrice,
                Remarks          = model.Remarks,

                // Task 4: Early Check-In details
                StandardCheckInDateTime = stdIn,
                ActualCheckInDateTime   = model.HasEarlyCheckIn ? model.ActualCheckInDateTime : null,
                EarlyCheckInMinutes     = model.HasEarlyCheckIn ? model.EarlyCheckInMinutes : null,
                EarlyCheckInCharge      = earlyCheckInCharge,
                EarlyCheckInRemarks     = model.HasEarlyCheckIn ? model.EarlyCheckInRemarks : null,

                // Task 4: Late Check-Out details
                StandardCheckOutDateTime = stdOut,
                ActualCheckOutDateTime   = model.HasLateCheckOut ? model.ActualCheckOutDateTime : null,
                LateCheckOutMinutes      = model.HasLateCheckOut ? model.LateCheckOutMinutes : null,
                LateCheckOutCharge       = lateCheckOutCharge,
                LateCheckOutRemarks      = model.HasLateCheckOut ? model.LateCheckOutRemarks : null
            };

            db.TblBookingDetails.Add(detail);
            await db.SaveChangesAsync();

            // --- Fallback master service for custom names if DB column is non-nullable ---
            int fallbackServiceId = await db.TblServices
                .Where(s => s.Status)
                .Select(s => s.ServiceId)
                .FirstOrDefaultAsync();

            // --- Persist TblBookingService rows with manual prices (Task 2) ---
            foreach (var selected in selectedServices)
            {
                string svcName = !string.IsNullOrWhiteSpace(selected.CustomServiceName)
                    ? selected.CustomServiceName.Trim()
                    : (!string.IsNullOrWhiteSpace(selected.ServiceName) ? selected.ServiceName.Trim() : "Additional Service");

                int assignedServiceId = (selected.ServiceId.HasValue && selected.ServiceId.Value > 0)
                    ? selected.ServiceId.Value
                    : fallbackServiceId;

                var bookingService = new TblBookingService
                {
                    BookingId         = booking.BookingId,
                    BookingDetailId   = detail.BookingDetailId,
                    ServiceId         = assignedServiceId,
                    CustomServiceName = svcName,
                    Qty               = selected.Qty,
                    UnitPrice         = selected.UnitPrice,
                    TotalAmount       = selected.Qty * selected.UnitPrice,
                    Notes             = selected.Notes,
                    ServiceDate       = selected.ServiceDate ?? DateTime.Now
                };

                db.TblBookingServices.Add(bookingService);
            }

            await db.SaveChangesAsync();

            // --- Mark room as Reserved ---
            var reservedStatusId = await db.TblRoomStatuses
                .AsNoTracking()
                .Where(s => s.StatusName == "Reserved")
                .Select(s => (int?)s.StatusId)
                .FirstOrDefaultAsync();

            if (reservedStatusId.HasValue)
            {
                await db.TblRooms
                    .Where(r => r.RoomId == model.RoomId)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(r => r.StatusId, reservedStatusId.Value));
            }

            await transaction.CommitAsync();
            return null; // success
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            var innerMsg = ex.InnerException?.InnerException?.Message
                        ?? ex.InnerException?.Message
                        ?? ex.Message;
            return $"An unexpected error occurred: {innerMsg}";
        }
    }

    // ─────────────────────────────────────────────
    // Edit booking helper & persistence (Tasks 1, 2)
    // ─────────────────────────────────────────────

    public async Task<BookingCreateViewModel?> GetBookingForEditAsync(int bookingId)
    {
        var booking = await db.TblBookings
            .Include(b => b.Customer)
            .Include(b => b.TblBookingDetails)
                .ThenInclude(d => d.Room)
            .Include(b => b.TblBookingServices)
                .ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null) return null;

        var detail = booking.TblBookingDetails.FirstOrDefault();

        DateTime checkIn = detail?.StandardCheckInDateTime ?? detail?.CheckInDateTime ?? DateTime.Today.AddHours(14);
        DateTime checkOut = detail?.StandardCheckOutDateTime ?? detail?.CheckOutDateTime ?? DateTime.Today.AddDays(1).AddHours(12);

        var vm = new BookingCreateViewModel
        {
            BookingId = booking.BookingId,
            BookingNo = booking.BookingNo,
            CustomerId = booking.CustomerId,
            CheckInDateTime = checkIn,
            CheckOutDateTime = checkOut,
            StandardCheckInDateTime = detail?.StandardCheckInDateTime ?? checkIn,
            StandardCheckOutDateTime = detail?.StandardCheckOutDateTime ?? checkOut,
            ActualCheckInDateTime = detail?.ActualCheckInDateTime,
            ActualCheckOutDateTime = detail?.ActualCheckOutDateTime,
            HasEarlyCheckIn = detail?.ActualCheckInDateTime.HasValue == true || (detail?.EarlyCheckInCharge > 0),
            EarlyCheckInMinutes = detail?.EarlyCheckInMinutes,
            EarlyCheckInCharge = detail?.EarlyCheckInCharge ?? 0m,
            EarlyCheckInRemarks = detail?.EarlyCheckInRemarks,
            HasLateCheckOut = detail?.ActualCheckOutDateTime.HasValue == true || (detail?.LateCheckOutCharge > 0),
            LateCheckOutMinutes = detail?.LateCheckOutMinutes,
            LateCheckOutCharge = detail?.LateCheckOutCharge ?? 0m,
            LateCheckOutRemarks = detail?.LateCheckOutRemarks,
            PricingMode = detail?.PricingMode ?? "Nightly",
            RoomId = detail?.RoomId ?? 0,
            RoomRate = detail?.RoomPrice ?? 0m,
            BillableUnits = detail?.BillableUnits ?? 0m,
            ExtraBedQty = detail?.ExtraBedQty ?? 0,
            ExtraBedPrice = detail?.ExtraBedPrice ?? 0m,
            Remarks = booking.Remarks,
            BookingSource = booking.BookingSource ?? "WalkIn",
            Services = booking.TblBookingServices
                .Where(s => s.GuestRequestId == null)
                .Select(s => new BookingServiceSelectionViewModel
                {
                    ServiceId = s.ServiceId,
                    ServiceName = s.Service?.ServiceName ?? s.CustomServiceName ?? "Service",
                    CustomServiceName = s.CustomServiceName,
                    UnitPrice = s.UnitPrice,
                    Qty = s.Qty,
                    Notes = s.Notes,
                    ServiceDate = s.ServiceDate
                }).ToList()
        };

        return vm;
    }

    public async Task<string?> UpdateBookingAsync(BookingCreateViewModel model)
    {
        if (model.CheckOutDateTime <= model.CheckInDateTime)
            return "Check-out date/time must be after check-in date/time.";

        if (model.ExtraBedQty < 0)
            return "Extra bed quantity cannot be negative.";

        if (model.PricingMode != "Nightly" && model.PricingMode != "Hourly")
            return "Pricing mode must be Nightly or Hourly.";

        if (model.RoomId <= 0)
            return "Please select a room.";

        if (model.CustomerId <= 0)
            return "Please select a customer.";

        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var booking = await db.TblBookings
                .Include(b => b.TblBookingDetails)
                .Include(b => b.TblBookingServices)
                .Include(b => b.TblServiceTokens)
                .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

            if (booking == null)
                return "The booking was not found.";

            if (booking.Status == "CheckedOut" || booking.Status == "Cancelled")
                return $"Cannot edit a reservation with status '{booking.Status}'.";

            var customer = await db.TblCustomers
                .Include(c => c.CustomerAccount)
                .FirstOrDefaultAsync(c => c.CustomerId == model.CustomerId);

            if (customer == null)
                return "The selected customer does not exist.";

            if (!customer.IsActive || (customer.CustomerAccount != null && !customer.CustomerAccount.IsActive))
                return "The selected customer is inactive. Please reactivate the customer before editing reservations.";

            var room = await db.TblRooms
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RoomId == model.RoomId);

            if (room == null)
                return "The selected room does not exist.";

            DateTime effectiveStart = (model.HasEarlyCheckIn && model.ActualCheckInDateTime.HasValue && model.ActualCheckInDateTime.Value < model.CheckInDateTime)
                ? model.ActualCheckInDateTime.Value
                : model.CheckInDateTime;

            DateTime effectiveEnd = (model.HasLateCheckOut && model.ActualCheckOutDateTime.HasValue && model.ActualCheckOutDateTime.Value > model.CheckOutDateTime)
                ? model.ActualCheckOutDateTime.Value
                : model.CheckOutDateTime;

            // Room overlap check excluding this booking's own detail
            bool alreadyBooked = await db.TblBookingDetails
                .AnyAsync(detail =>
                    detail.BookingId != model.BookingId &&
                    detail.RoomId == model.RoomId &&
                    detail.Booking != null &&
                    detail.Booking.Status != "Cancelled" &&
                    detail.Booking.Status != "CheckedOut" &&
                    detail.CheckInDateTime < effectiveEnd &&
                    detail.CheckOutDateTime > effectiveStart);

            if (alreadyBooked)
                return $"Room {room.RoomNo} is already booked for the selected date/time range.";

            DateOnly checkInDate = DateOnly.FromDateTime(model.CheckInDateTime);
            decimal billableUnits;
            decimal roomRate;

            if (model.PricingMode == "Nightly")
            {
                billableUnits = CalcBillableNights(model.CheckInDateTime, model.CheckOutDateTime);
                decimal? nightlyRate = await GetNightlyRateAsync(model.RoomId, checkInDate);
                if (nightlyRate == null || nightlyRate <= 0)
                    return $"No active nightly rate is configured for room {room.RoomNo}'s room type on {checkInDate:yyyy-MM-dd}.";
                roomRate = nightlyRate.Value;
            }
            else
            {
                billableUnits = CalcBillableHours(model.CheckInDateTime, model.CheckOutDateTime);
                decimal? hourlyRate = await GetHourlyRateAsync(model.RoomId, checkInDate);
                if (hourlyRate == null || hourlyRate <= 0)
                    return $"No active hourly rate is configured for room {room.RoomNo}'s room type on {checkInDate:yyyy-MM-dd}.";
                roomRate = hourlyRate.Value;
            }

            decimal extraBedRate = 0m;
            if (model.ExtraBedQty > 0)
            {
                decimal? savedExtraBedPrice = await GetExtraBedPriceAsync(room.RoomTypeId, checkInDate);
                if (savedExtraBedPrice == null || savedExtraBedPrice < 0)
                    return "No valid extra-bed price configured for this room type.";
                extraBedRate = savedExtraBedPrice.Value;
            }

            decimal earlyCheckInCharge = model.HasEarlyCheckIn ? Math.Max(0, model.EarlyCheckInCharge) : 0m;
            decimal lateCheckOutCharge = model.HasLateCheckOut ? Math.Max(0, model.LateCheckOutCharge) : 0m;

            var selectedServices = (model.Services ?? new())
                .Where(s => s.Qty > 0)
                .ToList();

            foreach (var s in selectedServices)
            {
                if (s.UnitPrice < 0)
                    return "Service unit price cannot be negative.";
            }

            decimal roomSubtotal = roomRate * billableUnits;
            decimal extraBedSubtotal = model.ExtraBedQty * extraBedRate * billableUnits;
            decimal totalRoomPrice = roomSubtotal + extraBedSubtotal + earlyCheckInCharge + lateCheckOutCharge;

            // Update booking
            booking.CustomerId = model.CustomerId;
            booking.Remarks = model.Remarks;

            // Update or create detail
            var detail = booking.TblBookingDetails.FirstOrDefault();
            DateTime stdIn = model.StandardCheckInDateTime ?? new DateTime(model.CheckInDateTime.Year, model.CheckInDateTime.Month, model.CheckInDateTime.Day, 14, 0, 0);
            DateTime stdOut = model.StandardCheckOutDateTime ?? new DateTime(model.CheckOutDateTime.Year, model.CheckOutDateTime.Month, model.CheckOutDateTime.Day, 12, 0, 0);

            if (detail == null)
            {
                detail = new TblBookingDetail
                {
                    BookingId = booking.BookingId
                };
                db.TblBookingDetails.Add(detail);
            }

            detail.RoomId = model.RoomId;
            detail.CheckInDateTime = effectiveStart;
            detail.CheckOutDateTime = effectiveEnd;
            detail.PricingMode = model.PricingMode;
            detail.BillableUnits = billableUnits;
            detail.RoomPrice = roomRate;
            detail.ExtraBedQty = model.ExtraBedQty;
            detail.ExtraBedPrice = extraBedRate;
            detail.TotalRoomPrice = totalRoomPrice;
            detail.Remarks = model.Remarks;

            detail.StandardCheckInDateTime = stdIn;
            detail.ActualCheckInDateTime = model.HasEarlyCheckIn ? model.ActualCheckInDateTime : null;
            detail.EarlyCheckInMinutes = model.HasEarlyCheckIn ? model.EarlyCheckInMinutes : null;
            detail.EarlyCheckInCharge = earlyCheckInCharge;
            detail.EarlyCheckInRemarks = model.HasEarlyCheckIn ? model.EarlyCheckInRemarks : null;

            detail.StandardCheckOutDateTime = stdOut;
            detail.ActualCheckOutDateTime = model.HasLateCheckOut ? model.ActualCheckOutDateTime : null;
            detail.LateCheckOutMinutes = model.HasLateCheckOut ? model.LateCheckOutMinutes : null;
            detail.LateCheckOutCharge = lateCheckOutCharge;
            detail.LateCheckOutRemarks = model.HasLateCheckOut ? model.LateCheckOutRemarks : null;

            // Update Services: remove existing non-guest-request services and tokens
            var existingInitialServices = booking.TblBookingServices
                .Where(s => s.GuestRequestId == null)
                .ToList();

            var existingInitialSvcIds = existingInitialServices.Select(s => s.BookingServiceId).ToList();

            var tokensToRemove = booking.TblServiceTokens
                .Where(t => existingInitialSvcIds.Contains(t.BookingServiceId))
                .ToList();

            if (tokensToRemove.Count > 0)
            {
                db.TblServiceTokens.RemoveRange(tokensToRemove);
            }

            db.TblBookingServices.RemoveRange(existingInitialServices);
            await db.SaveChangesAsync();

            int fallbackServiceId = await db.TblServices
                .Where(s => s.Status)
                .Select(s => s.ServiceId)
                .FirstOrDefaultAsync();

            foreach (var selected in selectedServices)
            {
                string svcName = !string.IsNullOrWhiteSpace(selected.CustomServiceName)
                    ? selected.CustomServiceName.Trim()
                    : (!string.IsNullOrWhiteSpace(selected.ServiceName) ? selected.ServiceName.Trim() : "Additional Service");

                int assignedServiceId = (selected.ServiceId.HasValue && selected.ServiceId.Value > 0)
                    ? selected.ServiceId.Value
                    : fallbackServiceId;

                var bookingService = new TblBookingService
                {
                    BookingId = booking.BookingId,
                    BookingDetailId = detail.BookingDetailId,
                    ServiceId = assignedServiceId,
                    CustomServiceName = svcName,
                    Qty = selected.Qty,
                    UnitPrice = selected.UnitPrice,
                    TotalAmount = selected.Qty * selected.UnitPrice,
                    Notes = selected.Notes,
                    ServiceDate = selected.ServiceDate ?? DateTime.Now
                };

                db.TblBookingServices.Add(bookingService);
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return null; // success
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            var innerMsg = ex.InnerException?.InnerException?.Message
                        ?? ex.InnerException?.Message
                        ?? ex.Message;
            return $"An unexpected error occurred while updating reservation: {innerMsg}";
        }
    }

    // ─────────────────────────────────────────────
    // Printable Service Tokens (Task 2)
    // ─────────────────────────────────────────────

    public async Task<List<TblServiceToken>> GenerateOrGetServiceTokensAsync(int bookingId, string? issuedBy)
    {
        // 1. Check if tokens were already generated to prevent duplicates
        var existingTokens = await db.TblServiceTokens
            .Where(t => t.BookingId == bookingId)
            .OrderBy(t => t.ServiceTokenId)
            .ToListAsync();

        if (existingTokens.Count > 0)
        {
            return existingTokens;
        }

        // 2. Load saved booking and service records
        var booking = await db.TblBookings
            .Include(b => b.TblBookingServices)
                .ThenInclude(s => s.Service)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null)
            return [];

        var tokens = new List<TblServiceToken>();
        var services = booking.TblBookingServices
            .Where(s => s.GuestRequestId == null && s.Qty > 0)
            .ToList();

        foreach (var svc in services)
        {
            int unitCount = Math.Max(1, (int)Math.Round(svc.Qty));
            string svcName = !string.IsNullOrWhiteSpace(svc.CustomServiceName)
                ? svc.CustomServiceName
                : (svc.Service?.ServiceName ?? "Hotel Service");

            for (int unit = 1; unit <= unitCount; unit++)
            {
                string tokenNumber = $"TK-{booking.BookingNo ?? booking.BookingId.ToString()}-S{svc.BookingServiceId}-U{unit}";
                tokens.Add(new TblServiceToken
                {
                    BookingId        = bookingId,
                    BookingServiceId = svc.BookingServiceId,
                    TokenNumber      = tokenNumber,
                    ServiceName      = svcName,
                    UnitNumber       = unit,
                    TotalUnits       = unitCount,
                    Status           = "Issued",
                    IssuedDate       = DateTime.Now,
                    IssuedBy         = issuedBy ?? "Hotel Staff",
                    Remarks          = svc.Notes
                });
            }
        }

        if (tokens.Count > 0)
        {
            db.TblServiceTokens.AddRange(tokens);
            await db.SaveChangesAsync();
        }

        return tokens;
    }

    public async Task<List<TblServiceToken>> GetServiceTokensByBookingIdAsync(int bookingId)
    {
        return await db.TblServiceTokens
            .Where(t => t.BookingId == bookingId)
            .OrderBy(t => t.ServiceTokenId)
            .ToListAsync();
    }

    // ─────────────────────────────────────────────
    // Confirm / Cancel
    // ─────────────────────────────────────────────

    public async Task<bool> ConfirmBookingAsync(int id)
    {
        try
        {
            var booking = await db.TblBookings
                .FirstOrDefaultAsync(x => x.BookingId == id);

            if (booking == null || booking.Status != "Pending")
                return false;

            booking.Status = "Confirmed";
            await db.SaveChangesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> CancelBookingAsync(int id)
    {
        try
        {
            var booking = await db.TblBookings
                .Include(x => x.TblBookingDetails)
                .FirstOrDefaultAsync(x => x.BookingId == id);

            if (booking == null)
                return false;

            if (booking.Status == "CheckedIn" ||
                booking.Status == "CheckedOut" ||
                booking.Status == "Cancelled")
            {
                return false;
            }

            booking.Status = "Cancelled";

            var availableStatus = await db.TblRoomStatuses
                .FirstOrDefaultAsync(s => s.StatusName == "Available");

            var reservedStatus = await db.TblRoomStatuses
                .FirstOrDefaultAsync(s => s.StatusName == "Reserved");

            if (availableStatus != null && reservedStatus != null)
            {
                foreach (var detail in booking.TblBookingDetails)
                {
                    var room = await db.TblRooms
                        .FirstOrDefaultAsync(r => r.RoomId == detail.RoomId);

                    if (room == null || room.StatusId != reservedStatus.StatusId)
                        continue;

                    bool anotherActiveBooking =
                        await db.TblBookingDetails.AnyAsync(other =>
                            other.RoomId == detail.RoomId &&
                            other.BookingId != booking.BookingId &&
                            other.Booking != null &&
                            other.Booking.Status != "Cancelled" &&
                            other.Booking.Status != "CheckedOut" &&
                            other.CheckInDateTime < detail.CheckOutDateTime &&
                            other.CheckOutDateTime > detail.CheckInDateTime);

                    if (!anotherActiveBooking)
                        room.StatusId = availableStatus.StatusId;
                }
            }

            await db.SaveChangesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
