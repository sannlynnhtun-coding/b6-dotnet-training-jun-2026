using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Controllers;

public class PublicBookingController : Controller
{
    private readonly AppDbContext _db;
    private readonly Booking_Service _bookingService;

    public PublicBookingController(
        AppDbContext db,
        Booking_Service bookingService)
    {
        _db = db;
        _bookingService = bookingService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Rooms(
        DateTime? checkIn,
        DateTime? checkOut)
    {
        if (!checkIn.HasValue || !checkOut.HasValue ||
            checkIn.Value.Date < DateTime.Today ||
            checkOut.Value.Date <= checkIn.Value.Date)
        {
            ViewBag.Error =
                "Please choose a valid check-in and check-out date.";

            return View(new List<TblRoom>());
        }

        var rooms = await _bookingService.GetAvailableRoomsAsync(
            checkIn.Value,
            checkOut.Value);

        ViewBag.CheckIn = checkIn.Value.ToString("yyyy-MM-ddTHH:mm");
        ViewBag.CheckOut = checkOut.Value.ToString("yyyy-MM-ddTHH:mm");

        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> Book(
        int roomId,
        DateTime checkIn,
        DateTime checkOut)
    {
        // Compare date only so that same-day check-in at midnight is allowed
        if (checkIn.Date < DateTime.Today ||
            checkOut.Date <= checkIn.Date)
        {
            return BadRequest(
                "Please choose valid booking dates.");
        }

        // Normalise times: check-in at 14:00, check-out at 11:00
        checkIn  = checkIn.Date.AddHours(14);
        checkOut = checkOut.Date.AddHours(11);

        var rooms = await _bookingService.GetAvailableRoomsAsync(
            checkIn, checkOut);

        if (!rooms.Any(r => r.RoomId == roomId))
        {
            return BadRequest(
                "This room is not available for the selected dates.");
        }

        var room = await _bookingService.GetRoomByIdAsync(roomId);

        if (room == null)
            return NotFound();

        ViewBag.Room = room;
        ViewBag.CheckIn = checkIn.ToString("yyyy-MM-ddTHH:mm");
        ViewBag.CheckOut = checkOut.ToString("yyyy-MM-ddTHH:mm");

        return View(new PublicBookingViewModel
        {
            RoomId = roomId,
            CheckInDateTime = checkIn,
            CheckOutDateTime = checkOut
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(
        PublicBookingViewModel model)
    {
        // Allow same-day bookings – compare date parts only
        if (model.CheckInDateTime.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.CheckInDateTime),
                "Check-in date cannot be in the past.");
        }

        if (model.CheckOutDateTime <= model.CheckInDateTime)
        {
            ModelState.AddModelError(
                nameof(model.CheckOutDateTime),
                "Check-out must be after check-in.");
        }

        if (!ModelState.IsValid)
        {
            var invalidRoom =
                await _bookingService.GetRoomByIdAsync(model.RoomId);

            ViewBag.Room = invalidRoom;
            ViewBag.CheckIn =
                model.CheckInDateTime.ToString("yyyy-MM-ddTHH:mm");
            ViewBag.CheckOut =
                model.CheckOutDateTime.ToString("yyyy-MM-ddTHH:mm");

            return View(model);
        }

        // Resolve customer: authenticated customer takes precedence
        TblCustomer? customer = null;
        var claimVal = User.FindFirst("CustomerId")?.Value;
        if (int.TryParse(claimVal, out var authCustId) && authCustId > 0)
        {
            customer = await _db.TblCustomers
                .Include(c => c.CustomerAccount)
                .FirstOrDefaultAsync(c => c.CustomerId == authCustId);
        }

        if (customer == null)
        {
            // Find existing customer by phone number or email to prevent duplicates
            var phone = model.Phone.Trim();
            var email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim().ToLowerInvariant();

            customer = await _db.TblCustomers
                .Include(c => c.CustomerAccount)
                .FirstOrDefaultAsync(c => c.Phone == phone || (!string.IsNullOrEmpty(email) && c.Email == email));

            if (customer == null)
            {
                customer = new TblCustomer
                {
                    CustomerCode = "CUST-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                    Name = model.Name.Trim(),
                    Phone = phone,
                    Email = email,
                    Address = model.Address?.Trim(),
                    IsActive = true,
                    CreatedDate = DateTime.Now
                };

                _db.TblCustomers.Add(customer);
                await _db.SaveChangesAsync();
            }
            else
            {
                // Update missing contact details
                if (string.IsNullOrWhiteSpace(customer.Email) && !string.IsNullOrWhiteSpace(email))
                    customer.Email = email;
                if (string.IsNullOrWhiteSpace(customer.Address) && !string.IsNullOrWhiteSpace(model.Address))
                    customer.Address = model.Address.Trim();
                await _db.SaveChangesAsync();
            }
        }

        // Validate customer account status
        if (!customer.IsActive || (customer.CustomerAccount != null && !customer.CustomerAccount.IsActive))
        {
            ModelState.AddModelError(string.Empty, "This customer account is currently inactive. Please contact the hotel front desk.");

            var inactiveRoom = await _bookingService.GetRoomByIdAsync(model.RoomId);
            ViewBag.Room = inactiveRoom;
            ViewBag.CheckIn = model.CheckInDateTime.ToString("yyyy-MM-ddTHH:mm");
            ViewBag.CheckOut = model.CheckOutDateTime.ToString("yyyy-MM-ddTHH:mm");
            return View(model);
        }

        // Reuse booking logic with Online source
        var bookingModel = new BookingCreateViewModel
        {
            CustomerId = customer.CustomerId,
            RoomId = model.RoomId,
            CheckInDateTime = model.CheckInDateTime,
            CheckOutDateTime = model.CheckOutDateTime,
            PricingMode = "Nightly",
            ExtraBedQty = model.ExtraBedQty,
            BookingSource = "Online",
            Remarks = model.Remarks,
            Services = []
        };

        var error = await _bookingService.CreateBookingAsync(
            bookingModel);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            ViewBag.Room =
                await _bookingService.GetRoomByIdAsync(model.RoomId);

            ViewBag.CheckIn =
                model.CheckInDateTime.ToString("yyyy-MM-ddTHH:mm");

            ViewBag.CheckOut =
                model.CheckOutDateTime.ToString("yyyy-MM-ddTHH:mm");

            return View(model);
        }

        TempData["BookingMessage"] =
            "Your booking request was received. Please wait for hotel staff to confirm it.";

        return RedirectToAction(nameof(Confirmation));
    }

    [HttpGet]
    public IActionResult Confirmation()
    {
        if (TempData["BookingMessage"] is not string message)
            return RedirectToAction(nameof(Index));

        ViewBag.Message = message;

        return View();
    }
}
