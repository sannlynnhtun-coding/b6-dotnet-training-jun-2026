using HotelBookingMvc.Web.Hubs;
using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;


namespace HotelBookingMvc.Web.Controllers;
public class RoomTransferController : Controller
{
    private readonly RoomTransfer_Service _transferService;
    private readonly IHubContext<HotelHub> _hubContext;

    public RoomTransferController(
        RoomTransfer_Service transferService,
        IHubContext<HotelHub> hubContext)
    {
        _transferService = transferService;
        _hubContext = hubContext;
    }

    // GET: /RoomTransfer
    public async Task<IActionResult> Index()
    {
        var transfers = await _transferService.GetRoomTransfersAsync();
        return View(transfers);
    }

    // GET: /RoomTransfer/Create
    [HttpGet]
    public async Task<IActionResult> Create(int? bookingDetailId)
    {
        var model = new RoomTransferViewModel();

        await LoadFormOptionsAsync(model, bookingDetailId);

        return View(model);
    }

    // POST: /RoomTransfer/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomTransferViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadFormOptionsAsync(model, model.BookingDetailId);
            return View(model);
        }

        var result = await _transferService.TransferRoomAsync(
            model.BookingDetailId,
            model.ToRoomId,
            model.Reason,
            model.Remarks);

        if (result.Success)
        {
            TempData["Success"] = result.Message;
            await _hubContext.Clients.All.SendAsync("HotelUpdated");
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, result.Message);
        await LoadFormOptionsAsync(model, model.BookingDetailId);
        return View(model);
    }

    // AJAX: Get available rooms for a selected booking stay
    [HttpGet]
    public async Task<IActionResult> GetAvailableRooms(int bookingDetailId)
    {
        var detail = await _transferService.GetBookingDetailByIdAsync(bookingDetailId);
        if (detail == null)
            return Json(new { success = false, message = "Stay not found" });

        var rooms = await _transferService.GetAvailableTargetRoomsAsync(bookingDetailId);

        return Json(new
        {
            success = true,
            currentRoomId = detail.RoomId,
            currentRoomNo = detail.Room?.RoomNo ?? "-",
            customerName = detail.Booking?.Customer?.Name ?? "Unknown",
            bookingNo = detail.Booking?.BookingNo ?? "-",
            rooms = rooms.Select(r => new
            {
                roomId = r.RoomId,
                roomNo = r.RoomNo,
                floor = r.Floor?.FloorName ?? "",
                roomType = r.RoomType?.RoomTypeName ?? ""
            })
        });
    }

    private async Task LoadFormOptionsAsync(RoomTransferViewModel model, int? selectedDetailId)
    {
        var activeStays = await _transferService.GetActiveBookingDetailsAsync();

        model.ActiveStays = activeStays.Select(d => new SelectListItem
        {
            Value = d.BookingDetailId.ToString(),
            Text = $"{d.Booking?.BookingNo} - {d.Booking?.Customer?.Name} (Room {d.Room?.RoomNo}) [{d.Booking?.Status}]",
            Selected = selectedDetailId.HasValue && d.BookingDetailId == selectedDetailId.Value
        }).ToList();

        int targetDetailId = selectedDetailId ?? (activeStays.FirstOrDefault()?.BookingDetailId ?? 0);

        if (targetDetailId > 0)
        {
            model.BookingDetailId = targetDetailId;
            var currentStay = activeStays.FirstOrDefault(d => d.BookingDetailId == targetDetailId);
            if (currentStay != null)
            {
                model.FromRoomId = currentStay.RoomId;
                model.FromRoomNo = currentStay.Room?.RoomNo ?? "-";
                model.BookingNo = currentStay.Booking?.BookingNo ?? "-";
                model.CustomerName = currentStay.Booking?.Customer?.Name ?? "-";
            }

            var availableRooms = await _transferService.GetAvailableTargetRoomsAsync(targetDetailId);
            model.AvailableRooms = availableRooms.Select(r => new SelectListItem
            {
                Value = r.RoomId.ToString(),
                Text = $"Room {r.RoomNo} - {r.Floor?.FloorName} ({r.RoomType?.RoomTypeName})",
                Selected = r.RoomId == model.ToRoomId
            }).ToList();
        }
    }
}
