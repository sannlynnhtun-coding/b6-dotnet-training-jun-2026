using HotelBookingMvc.Web.Hubs;
using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Controllers;
public class BookingController(
    Booking_Service bookingService,
    GuestRequest_Service guestRequestService,
    IHubContext<HotelHub> hubContext)
    : Controller
{
    // ─────────────────────────────────────────────
    // Form-loader helper
    // ─────────────────────────────────────────────

    private async Task LoadBookingFormAsync(BookingCreateViewModel model)
    {
        var customers = await bookingService.GetCustomersAsync();

        model.Customers = customers.Select(c => new SelectListItem
        {
            Value = c.CustomerId.ToString(),
            Text  = $"{c.Name} (Code: {c.CustomerCode} | Phone: {c.Phone ?? "N/A"})"
        }).ToList();

        if (model.CustomerId > 0 && !model.Customers.Any(c => c.Value == model.CustomerId.ToString()))
        {
            var cust = await bookingService.GetCustomersAsync();
            // In case customer was inactive or not loaded
            var singleCust = (await bookingService.GetBookingsAsync())
                .FirstOrDefault(b => b.CustomerId == model.CustomerId)?.Customer;
            if (singleCust != null)
            {
                model.Customers.Insert(0, new SelectListItem
                {
                    Value = singleCust.CustomerId.ToString(),
                    Text = $"{singleCust.Name} (Code: {singleCust.CustomerCode} | Phone: {singleCust.Phone ?? "N/A"})"
                });
            }
        }

        if (model.CheckOutDateTime > model.CheckInDateTime)
        {
            var rooms = await bookingService.GetAvailableRoomsAsync(
                model.CheckInDateTime,
                model.CheckOutDateTime);

            model.Rooms = rooms.Select(r => new SelectListItem
            {
                Value = r.RoomId.ToString(),
                Text  = $"Room {r.RoomNo} - {r.Floor?.FloorName} ({r.RoomType?.RoomTypeName})"
            }).ToList();

            if (model.RoomId > 0 && !model.Rooms.Any(r => r.Value == model.RoomId.ToString()))
            {
                var currentRoom = await bookingService.GetRoomByIdAsync(model.RoomId);
                if (currentRoom != null)
                {
                    model.Rooms.Insert(0, new SelectListItem
                    {
                        Value = currentRoom.RoomId.ToString(),
                        Text = $"Room {currentRoom.RoomNo} - {currentRoom.Floor?.FloorName} ({currentRoom.RoomType?.RoomTypeName}) [Current]"
                    });
                }
            }
        }

        model.AvailableServices = await bookingService.GetActiveServicesAsync();

        if (model.Services == null || model.Services.Count == 0)
        {
            model.Services = new List<BookingServiceSelectionViewModel>();
        }
    }

    // ─────────────────────────────────────────────
    // Index
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var bookings = await bookingService.GetBookingsAsync();
        return View(bookings);
    }

    // ─────────────────────────────────────────────
    // Details
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);

        if (booking == null)
            return NotFound();

        var detail = booking.TblBookingDetails.FirstOrDefault();

        decimal roomRate = detail?.RoomPrice ?? 0;
        decimal billableUnits = 0;

        if (detail != null)
        {
            if (detail.BillableUnits > 0)
            {
                billableUnits = detail.BillableUnits;
            }
            else if (detail.CheckOutDateTime > detail.CheckInDateTime)
            {
                billableUnits = string.Equals(detail.PricingMode, "Hourly", StringComparison.OrdinalIgnoreCase)
                    ? Booking_Service.CalcBillableHours(detail.CheckInDateTime, detail.CheckOutDateTime)
                    : Booking_Service.CalcBillableNights(detail.CheckInDateTime, detail.CheckOutDateTime);
            }
            else
            {
                billableUnits = 1;
            }
        }

        decimal roomSubtotal = roomRate * billableUnits;
        decimal extraBedSubtotal = (detail?.ExtraBedPrice ?? 0)
                                   * (detail?.ExtraBedQty ?? 0)
                                   * billableUnits;

        decimal earlyCheckInCharge = detail?.EarlyCheckInCharge ?? 0m;
        decimal lateCheckOutCharge = detail?.LateCheckOutCharge ?? 0m;

        // Only include initial (non-guest-request) services in the booking services subtotal
        decimal servicesSubtotal = booking.TblBookingServices
            .Where(s => s.GuestRequestId == null)
            .Sum(s => s.TotalAmount);

        // Fallback for legacy records where roomRate was zero or not recorded, but TotalRoomPrice was set
        if (roomSubtotal == 0 && extraBedSubtotal == 0 && detail != null && detail.TotalRoomPrice > 0)
        {
            roomSubtotal = detail.TotalRoomPrice;
        }

        // Pull approved Guest Request additional charges
        var (approvedSvcCharges, approvedBedCharges, approvedTotal) =
            await guestRequestService.GetApprovedAdditionalChargesAsync(booking.BookingId);

        // Fetch all guest requests for this booking (all statuses) for the panel
        var allGuestRequests = await guestRequestService.GetRequestsForBookingAsync(booking.BookingId);

        var vm = new BookingDetailViewModel
        {
            BookingId             = booking.BookingId,
            BookingNo             = booking.BookingNo ?? string.Empty,
            CustomerName          = booking.Customer?.Name ?? "-",
            CustomerPhone         = booking.Customer?.Phone,
            RoomNumber            = detail?.Room?.RoomNo?.ToString() ?? "-",
            RoomTypeName          = detail?.Room?.RoomType?.RoomTypeName ?? "-",
            CheckInDateTime       = detail?.CheckInDateTime  ?? default,
            CheckOutDateTime      = detail?.CheckOutDateTime ?? default,
            PricingMode           = detail?.PricingMode ?? "Nightly",
            BillableUnits         = billableUnits,
            RoomRate              = roomRate,
            ExtraBedQty           = detail?.ExtraBedQty    ?? 0,
            ExtraBedPrice         = detail?.ExtraBedPrice   ?? 0,
            RoomSubtotal          = roomSubtotal,
            ExtraBedSubtotal      = extraBedSubtotal,

            // Early Check-In details (Task 4)
            StandardCheckInDateTime = detail?.StandardCheckInDateTime,
            ActualCheckInDateTime   = detail?.ActualCheckInDateTime,
            EarlyCheckInMinutes     = detail?.EarlyCheckInMinutes,
            EarlyCheckInCharge      = earlyCheckInCharge,
            EarlyCheckInRemarks     = detail?.EarlyCheckInRemarks,

            // Late Check-Out details (Task 4)
            StandardCheckOutDateTime = detail?.StandardCheckOutDateTime,
            ActualCheckOutDateTime   = detail?.ActualCheckOutDateTime,
            LateCheckOutMinutes      = detail?.LateCheckOutMinutes,
            LateCheckOutCharge       = lateCheckOutCharge,
            LateCheckOutRemarks      = detail?.LateCheckOutRemarks,

            ServicesSubtotal      = servicesSubtotal,
            ApprovedRequestsTotal = approvedTotal,
            Amount                = roomSubtotal + extraBedSubtotal + earlyCheckInCharge + lateCheckOutCharge + servicesSubtotal + approvedTotal,
            Status                = booking.Status ?? "-",
            Remarks               = booking.Remarks,
            BookingDate           = booking.BookingDate,
            Services              = booking.TblBookingServices
                .Where(s => s.GuestRequestId == null)
                .Select(s => new BookingServiceDetailViewModel
                {
                    BookingServiceId = s.BookingServiceId,
                    ServiceName      = !string.IsNullOrWhiteSpace(s.CustomServiceName) ? s.CustomServiceName : (s.Service?.ServiceName ?? "-"),
                    Qty              = s.Qty,
                    UnitPrice        = s.UnitPrice,
                    TotalAmount      = s.TotalAmount,
                    Notes            = s.Notes,
                    ServiceDate      = s.ServiceDate
                }).ToList(),
            GuestRequestSummaries = allGuestRequests,
            ServiceTokensCount    = booking.TblServiceTokens.Count
        };

        return View(vm);
    }

    // ─────────────────────────────────────────────
    // Create GET
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var now = DateTime.Now;

        var model = new BookingCreateViewModel
        {
            CheckInDateTime          = now.Date.AddHours(14),         // 14:00 today
            CheckOutDateTime         = now.Date.AddDays(1).AddHours(12), // 12:00 tomorrow
            StandardCheckInDateTime  = now.Date.AddHours(14),
            StandardCheckOutDateTime = now.Date.AddDays(1).AddHours(12),
            PricingMode              = "Nightly",
            Services                 = []
        };

        await LoadBookingFormAsync(model);
        return View(model);
    }

    // ─────────────────────────────────────────────
    // Create POST
    // ─────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingCreateViewModel model)
    {
        if (model.CheckOutDateTime <= model.CheckInDateTime)
        {
            ModelState.AddModelError(
                nameof(model.CheckOutDateTime),
                "Check-out date/time must be after check-in.");
        }

        if (model.PricingMode != "Nightly" && model.PricingMode != "Hourly")
        {
            ModelState.AddModelError(
                nameof(model.PricingMode),
                "Pricing mode must be Nightly or Hourly.");
        }

        if (!ModelState.IsValid)
        {
            await LoadBookingFormAsync(model);
            return View(model);
        }

        string? saveError = await bookingService.CreateBookingAsync(model);

        if (saveError != null)
        {
            ModelState.AddModelError(string.Empty, saveError);
            await LoadBookingFormAsync(model);
            return View(model);
        }

        TempData["Success"] = "Booking created successfully.";
        await hubContext.Clients.All.SendAsync("HotelUpdated");

        return RedirectToAction(nameof(Index));
    }

    // ─────────────────────────────────────────────
    // Edit GET & POST (Tasks 1, 2)
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await bookingService.GetBookingForEditAsync(id);
        if (model == null)
            return NotFound();

        await LoadBookingFormAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BookingCreateViewModel model)
    {
        if (model.CheckOutDateTime <= model.CheckInDateTime)
        {
            ModelState.AddModelError(
                nameof(model.CheckOutDateTime),
                "Check-out date/time must be after check-in.");
        }

        if (model.PricingMode != "Nightly" && model.PricingMode != "Hourly")
        {
            ModelState.AddModelError(
                nameof(model.PricingMode),
                "Pricing mode must be Nightly or Hourly.");
        }

        if (!ModelState.IsValid)
        {
            await LoadBookingFormAsync(model);
            return View(model);
        }

        string? saveError = await bookingService.UpdateBookingAsync(model);

        if (saveError != null)
        {
            ModelState.AddModelError(string.Empty, saveError);
            await LoadBookingFormAsync(model);
            return View(model);
        }

        TempData["Success"] = $"Booking #{model.BookingNo} updated successfully.";
        await hubContext.Clients.All.SendAsync("HotelUpdated");

        return RedirectToAction(nameof(Details), new { id = model.BookingId });
    }

    // ─────────────────────────────────────────────
    // Confirm / Cancel (POST only)
    // ─────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        await bookingService.ConfirmBookingAsync(id);
        await hubContext.Clients.All.SendAsync("HotelUpdated");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        await bookingService.CancelBookingAsync(id);
        await hubContext.Clients.All.SendAsync("HotelUpdated");
        return RedirectToAction(nameof(Index));
    }

    // ─────────────────────────────────────────────
    // AJAX — Available rooms
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetAvailableRooms(
        string? checkIn,
        string? checkOut)
    {
        if (!DateTime.TryParse(checkIn,  out var checkInDt)  ||
            !DateTime.TryParse(checkOut, out var checkOutDt) ||
            checkOutDt <= checkInDt)
        {
            return Json(Array.Empty<object>());
        }

        var rooms = await bookingService.GetAvailableRoomsAsync(checkInDt, checkOutDt);

        var result = rooms.Select(r => new
        {
            id         = r.RoomId,
            roomNumber = r.RoomNo,
            floor      = r.Floor?.FloorName ?? "",
            roomType   = r.RoomType?.RoomTypeName ?? ""
        });

        return Json(result);
    }

    // ─────────────────────────────────────────────
    // AJAX — Room pricing breakdown (Task 3)
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetRoomPricingBreakdown(
        int roomId,
        string? checkIn,
        string? checkOut,
        string? pricingMode,
        int extraBedQty = 0)
    {
        if (roomId <= 0)
            return Json(new { success = false, errorMessage = "Please select a room." });

        if (!DateTime.TryParse(checkIn, out var checkInDt) ||
            !DateTime.TryParse(checkOut, out var checkOutDt) ||
            checkOutDt <= checkInDt)
        {
            return Json(new { success = false, errorMessage = "Please choose valid check-in and check-out dates." });
        }

        var breakdown = await bookingService.GetRoomPricingBreakdownAsync(
            roomId, checkInDt, checkOutDt, pricingMode ?? "Nightly", extraBedQty);

        return Json(new
        {
            success       = breakdown.Success,
            errorMessage  = breakdown.ErrorMessage,
            rate          = breakdown.Rate,
            billableUnits = breakdown.BillableUnits,
            roomTotal     = breakdown.RoomTotal,
            extraBedRate  = breakdown.ExtraBedRate,
            extraBedTotal = breakdown.ExtraBedTotal
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetRoomPrice(
        int roomId,
        string? checkInDate)
    {
        DateOnly date = DateOnly.FromDateTime(DateTime.Today);

        if (!string.IsNullOrWhiteSpace(checkInDate) &&
            DateTime.TryParse(checkInDate, out var parsed))
        {
            date = DateOnly.FromDateTime(parsed);
        }

        var nightlyRate = await bookingService.GetNightlyRateAsync(roomId, date);
        var hourlyRate  = await bookingService.GetHourlyRateAsync(roomId, date);

        return Json(new
        {
            success     = nightlyRate.HasValue || hourlyRate.HasValue,
            nightlyRate = nightlyRate,
            hourlyRate  = hourlyRate
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetExtraBedPrice(
        int roomId,
        string? checkInDate)
    {
        DateOnly date = DateOnly.FromDateTime(DateTime.Today);

        if (!string.IsNullOrWhiteSpace(checkInDate) &&
            DateTime.TryParse(checkInDate, out var parsed))
        {
            date = DateOnly.FromDateTime(parsed);
        }

        var room = await bookingService.GetRoomByIdAsync(roomId);

        if (room == null)
            return Json(new { success = false, price = 0m });

        var price = await bookingService.GetExtraBedPriceAsync(room.RoomTypeId, date);

        return Json(new
        {
            success = price.HasValue,
            price   = price ?? 0m
        });
    }

    // ─────────────────────────────────────────────
    // Printable Service Tokens (Task 2)
    // ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> PrintServiceTokens(int id)
    {
        var booking = await bookingService.GetBookingByIdAsync(id);
        if (booking == null)
            return NotFound();

        var tokens = await bookingService.GenerateOrGetServiceTokensAsync(id, User.Identity?.Name ?? "Hotel Staff");
        ViewBag.Booking = booking;

        return View(tokens);
    }
}
