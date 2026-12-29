using HotelBookingMvc.Web.Hubs;
using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HotelBookingMvc.Web.Controllers;
public class GuestRequestsController : Controller
{
    private readonly GuestRequest_Service _requestService;
    private readonly IHubContext<HotelHub> _hubContext;

    public GuestRequestsController(
        GuestRequest_Service requestService,
        IHubContext<HotelHub> hubContext)
    {
        _requestService = requestService;
        _hubContext = hubContext;
    }

    // ─────────────────────────────────────────────
    // Index (List with filters & metrics)
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Index(
        string? keyword,
        string? type,
        string? status,
        string? date)
    {
        var vm = await _requestService.GetIndexAsync(keyword, type, status, date);
        return View(vm);
    }

    // ─────────────────────────────────────────────
    // Create GET
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Create(int? bookingId)
    {
        var model = new GuestRequestCreateViewModel
        {
            RequestDate = DateTime.Now,
            RequestType = "Both"
        };

        if (bookingId.HasValue && bookingId.Value > 0)
        {
            var summary = await _requestService.GetBookingSummaryForRequestAsync(bookingId.Value);
            if (summary != null)
            {
                model.BookingId = summary.BookingId;
                model.BookingNo = summary.BookingNo;
                model.CustomerName = summary.CustomerName;
                model.CustomerPhone = summary.CustomerPhone;
                model.RoomNumber = summary.RoomNumber;
                model.RoomTypeName = summary.RoomTypeName;
                model.CheckInDateTime = summary.CheckInDateTime;
                model.CheckOutDateTime = summary.CheckOutDateTime;
                model.BookingStatus = summary.BookingStatus;
                model.ConfiguredExtraBedRate = summary.ConfiguredExtraBedRate;
            }
        }

        await PopulateDropdownsAsync(model);
        return View(model);
    }

    // ─────────────────────────────────────────────
    // Create POST
    // ─────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GuestRequestCreateViewModel model)
    {
        // Require at least one line item
        bool hasServices = model.Services.Any(s => s.ServiceId > 0 && s.Qty > 0);
        bool hasExtraBeds = model.ExtraBeds.Any(b => b.Qty > 0);

        if (!hasServices && !hasExtraBeds)
        {
            ModelState.AddModelError(string.Empty, "Please add at least one Service line or Extra Bed line to this request.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(model);
            if (model.BookingId > 0)
            {
                var summary = await _requestService.GetBookingSummaryForRequestAsync(model.BookingId);
                if (summary != null)
                {
                    model.BookingNo = summary.BookingNo;
                    model.CustomerName = summary.CustomerName;
                    model.CustomerPhone = summary.CustomerPhone;
                    model.RoomNumber = summary.RoomNumber;
                    model.RoomTypeName = summary.RoomTypeName;
                    model.CheckInDateTime = summary.CheckInDateTime;
                    model.CheckOutDateTime = summary.CheckOutDateTime;
                    model.BookingStatus = summary.BookingStatus;
                    model.ConfiguredExtraBedRate = summary.ConfiguredExtraBedRate;
                }
            }
            return View(model);
        }

        try
        {
            string staffUsername = User.Identity?.Name ?? "Staff";
            int requestId = await _requestService.CreateRequestAsync(model, staffUsername);

            TempData["Success"] = "Guest request submitted successfully.";
            await _hubContext.Clients.All.SendAsync("HotelUpdated");

            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateDropdownsAsync(model);
            return View(model);
        }
    }

    // ─────────────────────────────────────────────
    // Details
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _requestService.GetDetailsAsync(id);
        if (vm == null)
            return NotFound();

        return View(vm);
    }

    // ─────────────────────────────────────────────
    // Update Status (Lifecycle Management)
    // ─────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus)
    {
        try
        {
            string staffUsername = User.Identity?.Name ?? "Staff";
            await _requestService.UpdateRequestStatusAsync(id, newStatus, staffUsername);

            TempData["Success"] = $"Request status changed to '{newStatus}' successfully.";
            await _hubContext.Clients.All.SendAsync("HotelUpdated");
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // ─────────────────────────────────────────────
    // AJAX: Get Booking Summary on dropdown change
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetBookingSummary(int bookingId)
    {
        var summary = await _requestService.GetBookingSummaryForRequestAsync(bookingId);
        if (summary == null)
            return Json(new { success = false, message = "Booking not found." });

        return Json(new
        {
            success = true,
            bookingNo = summary.BookingNo,
            customerName = summary.CustomerName,
            customerPhone = summary.CustomerPhone,
            roomNumber = summary.RoomNumber,
            roomTypeName = summary.RoomTypeName,
            checkIn = summary.CheckInDateTime?.ToString("dd MMM yyyy, hh:mm tt"),
            checkOut = summary.CheckOutDateTime?.ToString("dd MMM yyyy, hh:mm tt"),
            status = summary.BookingStatus,
            extraBedRate = summary.ConfiguredExtraBedRate
        });
    }

    private async Task PopulateDropdownsAsync(GuestRequestCreateViewModel model)
    {
        model.EligibleBookings = await _requestService.GetEligibleBookingsAsync();
        model.AvailableServices = await _requestService.GetAvailableServicesAsync();
    }
}
