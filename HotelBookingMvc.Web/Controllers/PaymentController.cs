
using HotelBookingMvc.Web.Hubs;
using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;


namespace HotelBookingMvc.Web.Controllers;
public class PaymentController : Controller
{
    private readonly Payment_Service _paymentService;
    private readonly IHubContext<HotelHub> _hubContext;

    public PaymentController(
        Payment_Service paymentService,
        IHubContext<HotelHub> hubContext)
    {
        _paymentService = paymentService;
        _hubContext = hubContext;
    }

    // Payment List with From Date and To Date filters
    [HttpGet]
    public async Task<IActionResult> Index(
        DateTime? fromDate,
        DateTime? toDate)
    {
        // Validate the selected date range.
        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            ModelState.AddModelError(
                "",
                "From Date cannot be later than To Date.");

            ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");

            var allPayments =
                await _paymentService.GetPaymentsAsync();

            return View(allPayments);
        }

        // Get existing payment view models.
        var payments =
            await _paymentService.GetPaymentsAsync();

        // Filter payments by PaymentDate.
        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;

            payments = payments
                .Where(p => p.PaymentDate >= startDate)
                .ToList();
        }

        if (toDate.HasValue)
        {
            // Include the entire To Date, including its time portion.
            var endExclusive = toDate.Value.Date.AddDays(1);

            payments = payments
                .Where(p => p.PaymentDate < endExclusive)
                .ToList();
        }

        // Keep selected dates in the filter inputs.
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

        return View(payments);
    }

    // Create Payment
    [HttpGet]
    public async Task<IActionResult> Create(int? bookingId)
    {
        var model = new PaymentViewModel();

        if (bookingId.HasValue)
        {
            var summary =
                await _paymentService
                    .GetBookingPaymentSummaryAsync(bookingId.Value);

            if (summary != null)
            {
                model = summary;
            }
        }

        await LoadBookings(model);

        return View(model);
    }

    // Save Payment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        PaymentViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadBookings(model);
            return View(model);
        }

        var result =
            await _paymentService.CreatePaymentAsync(model);

        if (result.Success)
        {
            TempData["Success"] = result.Message;

            await _hubContext.Clients.All.SendAsync("HotelUpdated");

            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", result.Message);

        var summary =
            await _paymentService
                .GetBookingPaymentSummaryAsync(model.BookingId);

        if (summary != null)
        {
            model.BookingNo = summary.BookingNo;
            model.CustomerName = summary.CustomerName;
            model.TotalAmount = summary.TotalAmount;
            model.PaidAmount = summary.PaidAmount;
            model.RemainingAmount = summary.RemainingAmount;
        }

        await LoadBookings(model);

        return View(model);
    }

    // AJAX - Get booking payment information
    [HttpGet]
    public async Task<IActionResult> GetBookingSummary(int bookingId)
    {
        var summary =
            await _paymentService
                .GetBookingPaymentSummaryAsync(bookingId);

        if (summary == null)
        {
            return Json(new
            {
                success = false
            });
        }

        return Json(new
        {
            success = true,
            bookingNo = summary.BookingNo,
            customerName = summary.CustomerName,
            totalAmount = summary.TotalAmount,
            paidAmount = summary.PaidAmount,
            remainingAmount = summary.RemainingAmount
        });
    }

    private async Task LoadBookings(PaymentViewModel model)
    {
        var bookings =
            await _paymentService.GetPaymentBookingsAsync();

        model.Bookings = bookings.Select(x => new SelectListItem
        {
            Value = x.BookingId.ToString(),

            Text =
                $"{x.BookingNo} - {(x.TblBookingDetails.Sum(d => d.TotalRoomPrice) + x.TblBookingServices.Sum(s => s.TotalAmount)):N2} MMK",

            Selected = x.BookingId == model.BookingId

        }).ToList();

        var banks =
            await _paymentService.GetActiveBanksAsync();

        model.Banks = banks.Select(b => new SelectListItem
        {
            Value = b.BankingId.ToString(),

            Text =
                $"{b.BankName} - {b.AccountNumber} ({b.AccountName})",

            Selected = b.BankingId == model.BankingId

        }).ToList();
    }

    // Verify online payment voucher slip
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int paymentId)
    {
        var staffName = User.Identity?.Name ?? "Staff";
        var result = await _paymentService.VerifyPaymentAsync(paymentId, staffName);

        if (result.Success)
        {
            TempData["Success"] = result.Message;
            await _hubContext.Clients.All.SendAsync("HotelUpdated");
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // Reject online payment voucher slip
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int paymentId, string reason)
    {
        var staffName = User.Identity?.Name ?? "Staff";
        var result = await _paymentService.RejectPaymentAsync(paymentId, staffName, reason ?? "Slip verification failed.");

        if (result.Success)
        {
            TempData["Success"] = result.Message;
            await _hubContext.Clients.All.SendAsync("HotelUpdated");
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
