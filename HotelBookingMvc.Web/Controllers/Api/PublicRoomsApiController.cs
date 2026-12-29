using Hotelbooking.Database.Context;
using Hotelbooking.Database.DTOs;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Controllers.Api;

[ApiController]
[Route("api/public")]
public class PublicRoomsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly Room_Service _roomService;
    private readonly Booking_Service _bookingService;

    public PublicRoomsApiController(
        AppDbContext db,
        Room_Service roomService,
        Booking_Service bookingService)
    {
        _db = db;
        _roomService = roomService;
        _bookingService = bookingService;
    }

    // ── GET: /api/public/rooms ──────────────────────────────────
    [HttpGet("rooms")]
    public async Task<ActionResult<List<PublicRoomDto>>> GetAllRooms()
    {
        var rooms = await _db.TblRooms
            .Include(r => r.Floor)
            .Include(r => r.RoomType)
            .Include(r => r.Status)
            .Where(r => r.Status == null || r.Status.StatusName != "Maintenance")
            .OrderBy(r => r.RoomNo)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = new List<PublicRoomDto>();

        foreach (var r in rooms)
        {
            var nightlyRate = await _bookingService.GetNightlyRateAsync(r.RoomId, today) ?? 0m;
            var hourlyRate = await _bookingService.GetHourlyRateAsync(r.RoomId, today) ?? 0m;
            var extraBedRate = await _bookingService.GetExtraBedPriceAsync(r.RoomTypeId, today) ?? 0m;

            string roomTypeName = r.RoomType?.RoomTypeName ?? "Standard Room";
            string desc = !string.IsNullOrWhiteSpace(r.Description)
                ? r.Description
                : (r.RoomType?.Description ?? $"Spacious {roomTypeName} with luxury amenities, city view, and high-speed Wi-Fi.");

            var amenities = GetDefaultAmenities(roomTypeName);

            result.Add(new PublicRoomDto
            {
                RoomId = r.RoomId,
                RoomNo = r.RoomNo,
                RoomTypeId = r.RoomTypeId,
                RoomTypeName = roomTypeName,
                FloorName = r.Floor?.FloorName ?? "Main Building",
                MaxGuest = r.RoomType?.MaxGuest ?? 2,
                Description = desc,
                NightlyRate = nightlyRate,
                HourlyRate = hourlyRate,
                ExtraBedRate = extraBedRate,
                ImageUrl = GetRoomImageUrl(r.RoomId, r.RoomTypeId),
                Amenities = amenities,
                IsAvailable = r.Status?.StatusName != "Occupied" && r.Status?.StatusName != "Reserved"
            });
        }

        return Ok(result);
    }

    // ── GET: /api/public/rooms/available ────────────────────────
    [HttpGet("rooms/available")]
    public async Task<ActionResult<List<PublicRoomDto>>> GetAvailableRooms(
        [FromQuery] DateTime? checkIn,
        [FromQuery] DateTime? checkOut,
        [FromQuery] string? pricingMode = "Nightly",
        [FromQuery] int? roomTypeId = null)
    {
        if (!checkIn.HasValue || !checkOut.HasValue || checkOut.Value <= checkIn.Value)
        {
            return BadRequest("Valid check-in and check-out dates are required.");
        }

        var availableRooms = await _bookingService.GetAvailableRoomsAsync(checkIn.Value, checkOut.Value);

        if (roomTypeId.HasValue && roomTypeId.Value > 0)
        {
            availableRooms = availableRooms.Where(r => r.RoomTypeId == roomTypeId.Value).ToList();
        }

        var checkInDate = DateOnly.FromDateTime(checkIn.Value);
        var result = new List<PublicRoomDto>();

        foreach (var r in availableRooms)
        {
            var nightlyRate = await _bookingService.GetNightlyRateAsync(r.RoomId, checkInDate) ?? 0m;
            var hourlyRate = await _bookingService.GetHourlyRateAsync(r.RoomId, checkInDate) ?? 0m;
            var extraBedRate = await _bookingService.GetExtraBedPriceAsync(r.RoomTypeId, checkInDate) ?? 0m;

            string roomTypeName = r.RoomType?.RoomTypeName ?? "Standard Room";
            string desc = !string.IsNullOrWhiteSpace(r.Description)
                ? r.Description
                : (r.RoomType?.Description ?? $"Comfortable {roomTypeName} with complimentary breakfast and premier service.");

            result.Add(new PublicRoomDto
            {
                RoomId = r.RoomId,
                RoomNo = r.RoomNo,
                RoomTypeId = r.RoomTypeId,
                RoomTypeName = roomTypeName,
                FloorName = r.Floor?.FloorName ?? "Main Building",
                MaxGuest = r.RoomType?.MaxGuest ?? 2,
                Description = desc,
                NightlyRate = nightlyRate,
                HourlyRate = hourlyRate,
                ExtraBedRate = extraBedRate,
                ImageUrl = GetRoomImageUrl(r.RoomId, r.RoomTypeId),
                Amenities = GetDefaultAmenities(roomTypeName),
                IsAvailable = true
            });
        }

        return Ok(result);
    }

    // ── GET: /api/public/rooms/{id} ─────────────────────────────
    [HttpGet("rooms/{id}")]
    public async Task<ActionResult<PublicRoomDto>> GetRoomById(int id)
    {
        var room = await _bookingService.GetRoomByIdAsync(id);
        if (room == null)
            return NotFound("Room not found.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var nightlyRate = await _bookingService.GetNightlyRateAsync(room.RoomId, today) ?? 0m;
        var hourlyRate = await _bookingService.GetHourlyRateAsync(room.RoomId, today) ?? 0m;
        var extraBedRate = await _bookingService.GetExtraBedPriceAsync(room.RoomTypeId, today) ?? 0m;

        string roomTypeName = room.RoomType?.RoomTypeName ?? "Standard Room";
        string desc = !string.IsNullOrWhiteSpace(room.Description)
            ? room.Description
            : (room.RoomType?.Description ?? $"Luxury {roomTypeName} at KS7 Hotel.");

        var dto = new PublicRoomDto
        {
            RoomId = room.RoomId,
            RoomNo = room.RoomNo,
            RoomTypeId = room.RoomTypeId,
            RoomTypeName = roomTypeName,
            FloorName = room.Floor?.FloorName ?? "Main Building",
            MaxGuest = room.RoomType?.MaxGuest ?? 2,
            Description = desc,
            NightlyRate = nightlyRate,
            HourlyRate = hourlyRate,
            ExtraBedRate = extraBedRate,
            ImageUrl = GetRoomImageUrl(room.RoomId, room.RoomTypeId),
            Amenities = GetDefaultAmenities(roomTypeName),
            IsAvailable = room.Status?.StatusName != "Maintenance" && room.Status?.StatusName != "Occupied"
        };

        return Ok(dto);
    }

    // ── GET: /api/public/room-types ─────────────────────────────
    [HttpGet("room-types")]
    public async Task<ActionResult<List<PublicRoomTypeDto>>> GetRoomTypes()
    {
        var types = await _db.TblRoomTypes
            .Include(t => t.TblRooms)
            .Where(t => t.Status)
            .OrderBy(t => t.RoomTypeName)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var result = new List<PublicRoomTypeDto>();

        foreach (var t in types)
        {
            var firstRoom = t.TblRooms.FirstOrDefault();
            decimal nightly = 0m;
            decimal hourly = 0m;

            if (firstRoom != null)
            {
                nightly = await _bookingService.GetNightlyRateAsync(firstRoom.RoomId, today) ?? 0m;
                hourly = await _bookingService.GetHourlyRateAsync(firstRoom.RoomId, today) ?? 0m;
            }

            result.Add(new PublicRoomTypeDto
            {
                RoomTypeId = t.RoomTypeId,
                RoomTypeName = t.RoomTypeName,
                Description = t.Description ?? $"Elegant {t.RoomTypeName} designed for ultimate relaxation and comfort.",
                MaxGuest = t.MaxGuest,
                StartingNightlyRate = nightly,
                StartingHourlyRate = hourly,
                ImageUrl = GetRoomTypeImageUrl(t.RoomTypeId),
                AvailableRoomsCount = t.TblRooms.Count,
                Features = GetDefaultAmenities(t.RoomTypeName)
            });
        }

        return Ok(result);
    }

    // ── GET: /api/public/services ───────────────────────────────
    [HttpGet("services")]
    public async Task<ActionResult<List<PublicServiceDto>>> GetActiveServices()
    {
        var services = await _db.TblServices
            .Include(s => s.ServiceCategory)
            .Where(s => s.Status)
            .OrderBy(s => s.ServiceName)
            .ToListAsync();

        var result = services.Select(s => new PublicServiceDto
        {
            ServiceId = s.ServiceId,
            ServiceName = s.ServiceName,
            Description = s.Description ?? "Premium hotel amenity",
            Price = s.Price,
            CategoryName = s.ServiceCategory?.CategoryName ?? "General",
            ImageUrl = $"/images/services/{s.ServiceId}.jpg"
        }).ToList();

        return Ok(result);
    }

    // ── GET: /api/public/banking ────────────────────────────────
    [HttpGet("banking")]
    public async Task<ActionResult<List<PublicBankingDto>>> GetBankingAccounts()
    {
        var bankings = await _db.TblBankings
            .Where(b => b.Status)
            .OrderBy(b => b.BankName)
            .ToListAsync();

        var result = bankings.Select(b => new PublicBankingDto
        {
            BankingId = b.BankingId,
            BankName = b.BankName,
            AccountName = b.AccountName,
            AccountNumber = b.AccountNumber,
            QrImagePath = b.QrImagePath,
            Status = b.Status
        }).ToList();

        return Ok(result);
    }

    // ── Helper methods ──────────────────────────────────────────

    private static string GetRoomImageUrl(int roomId, int roomTypeId)
    {
        // Deterministic high-quality hotel photos based on room type
        return (roomTypeId % 4) switch
        {
            1 => "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=80",
            2 => "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80",
            3 => "https://images.unsplash.com/photo-1618773928121-c32242e63f39?auto=format&fit=crop&w=1200&q=80",
            _ => "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1200&q=80"
        };
    }

    private static string GetRoomTypeImageUrl(int roomTypeId)
    {
        return (roomTypeId % 4) switch
        {
            1 => "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1200&q=80",
            2 => "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80",
            3 => "https://images.unsplash.com/photo-1618773928121-c32242e63f39?auto=format&fit=crop&w=1200&q=80",
            _ => "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1200&q=80"
        };
    }

    private static List<string> GetDefaultAmenities(string roomTypeName)
    {
        var amenities = new List<string>
        {
            "High-Speed Wi-Fi",
            "Smart Air Conditioning",
            "King / Queen Plush Bedding",
            "Private En-suite Luxury Bathroom",
            "Flat-screen 4K TV",
            "Electric Kettle & Tea/Coffee Station"
        };

        if (roomTypeName.Contains("Suite", StringComparison.OrdinalIgnoreCase) ||
            roomTypeName.Contains("Deluxe", StringComparison.OrdinalIgnoreCase))
        {
            amenities.Add("Bathtub & Rain Shower");
            amenities.Add("Private Balcony & City View");
            amenities.Add("Complimentary Mini-Bar");
        }

        return amenities;
    }
}

