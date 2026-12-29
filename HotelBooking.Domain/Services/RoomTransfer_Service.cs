using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingMvc.Web.Services;

public class RoomTransfer_Service
{
    private readonly AppDbContext _db;

    public RoomTransfer_Service(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<RoomTransferListItemViewModel>> GetRoomTransfersAsync()
    {
        var transfers = await _db.TblRoomTransfers
            .Include(t => t.BookingDetail)
                .ThenInclude(d => d.Booking)
                    .ThenInclude(b => b!.Customer)
            .Include(t => t.FromRoom)
            .Include(t => t.ToRoom)
            .OrderByDescending(t => t.TransferDate)
            .ToListAsync();

        return transfers.Select(t => new RoomTransferListItemViewModel
        {
            RoomTransferId = t.RoomTransferId,
            BookingNo = t.BookingDetail?.Booking?.BookingNo ?? "-",
            CustomerName = t.BookingDetail?.Booking?.Customer?.Name ?? "Unknown",
            FromRoomNo = t.FromRoom?.RoomNo ?? "-",
            ToRoomNo = t.ToRoom?.RoomNo ?? "-",
            TransferDate = t.TransferDate,
            Reason = t.Reason,
            Remarks = t.Remarks
        }).ToList();
    }

    public async Task<List<TblBookingDetail>> GetActiveBookingDetailsAsync()
    {
        return await _db.TblBookingDetails
            .Include(d => d.Booking)
                .ThenInclude(b => b!.Customer)
            .Include(d => d.Room)
                .ThenInclude(r => r!.RoomType)
            .Where(d => d.Booking != null &&
                        (d.Booking.Status == "CheckedIn" || d.Booking.Status == "Confirmed"))
            .OrderByDescending(d => d.BookingId)
            .ToListAsync();
    }

    public async Task<TblBookingDetail?> GetBookingDetailByIdAsync(int bookingDetailId)
    {
        return await _db.TblBookingDetails
            .Include(d => d.Booking)
                .ThenInclude(b => b!.Customer)
            .Include(d => d.Room)
                .ThenInclude(r => r!.RoomType)
            .FirstOrDefaultAsync(d => d.BookingDetailId == bookingDetailId);
    }

    public async Task<List<TblRoom>> GetAvailableTargetRoomsAsync(int bookingDetailId)
    {
        var detail = await _db.TblBookingDetails.FirstOrDefaultAsync(d => d.BookingDetailId == bookingDetailId);
        if (detail == null) return [];

        var checkIn = detail.CheckInDateTime;
        var checkOut = detail.CheckOutDateTime;
        var currentRoomId = detail.RoomId;

        // Rooms with overlapping bookings (excluding current detail's booking)
        var bookedRoomIds = await _db.TblBookingDetails
            .Where(d =>
                d.BookingDetailId != detail.BookingDetailId &&
                d.Booking != null &&
                d.Booking.Status != "Cancelled" &&
                d.Booking.Status != "CheckedOut" &&
                d.CheckInDateTime < checkOut &&
                d.CheckOutDateTime > checkIn)
            .Select(d => d.RoomId)
            .Distinct()
            .ToListAsync();

        return await _db.TblRooms
            .Include(r => r.Floor)
            .Include(r => r.RoomType)
            .Include(r => r.Status)
            .Where(r =>
                r.RoomId != currentRoomId &&
                (r.Status == null || r.Status.StatusName != "Maintenance") &&
                !bookedRoomIds.Contains(r.RoomId))
            .OrderBy(r => r.RoomNo)
            .ToListAsync();
    }

    public async Task<(bool Success, string Message)> TransferRoomAsync(
        int bookingDetailId,
        int toRoomId,
        string reason,
        string? remarks)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var detail = await _db.TblBookingDetails
                .Include(d => d.Booking)
                .FirstOrDefaultAsync(d => d.BookingDetailId == bookingDetailId);

            if (detail == null)
                return (false, "Booking stay record not found.");

            if (detail.Booking == null ||
                (detail.Booking.Status != "Confirmed" && detail.Booking.Status != "CheckedIn"))
            {
                return (false, "Only Confirmed or Checked-in bookings can be transferred.");
            }

            if (detail.RoomId == toRoomId)
                return (false, "The target room must be different from the current room.");

            var toRoom = await _db.TblRooms
                .Include(r => r.Status)
                .FirstOrDefaultAsync(r => r.RoomId == toRoomId);

            if (toRoom == null)
                return (false, "Target room not found.");

            if (toRoom.Status != null && toRoom.Status.StatusName == "Maintenance")
                return (false, $"Room {toRoom.RoomNo} is under maintenance.");

            // Overlap check for target room
            bool isTargetBooked = await _db.TblBookingDetails
                .AnyAsync(d =>
                    d.BookingDetailId != detail.BookingDetailId &&
                    d.RoomId == toRoomId &&
                    d.Booking != null &&
                    d.Booking.Status != "Cancelled" &&
                    d.Booking.Status != "CheckedOut" &&
                    d.CheckInDateTime < detail.CheckOutDateTime &&
                    d.CheckOutDateTime > detail.CheckInDateTime);

            if (isTargetBooked)
                return (false, $"Room {toRoom.RoomNo} is already booked for the stay duration.");

            int fromRoomId = detail.RoomId;

            // 1. Create Room Transfer record
            var transfer = new TblRoomTransfer
            {
                BookingDetailId = detail.BookingDetailId,
                FromRoomId = fromRoomId,
                ToRoomId = toRoomId,
                TransferDate = DateTime.Now,
                Reason = reason,
                Remarks = remarks
            };
            _db.TblRoomTransfers.Add(transfer);

            // 2. Update booking detail to the new room
            detail.RoomId = toRoomId;

            // 3. Update room statuses
            var availableStatus = await _db.TblRoomStatuses.FirstOrDefaultAsync(s => s.StatusName == "Available");
            var reservedStatus = await _db.TblRoomStatuses.FirstOrDefaultAsync(s => s.StatusName == "Reserved");
            var occupiedStatus = await _db.TblRoomStatuses.FirstOrDefaultAsync(s => s.StatusName == "Occupied");

            // Update toRoom status
            if (detail.Booking.Status == "CheckedIn" && occupiedStatus != null)
            {
                toRoom.StatusId = occupiedStatus.StatusId;
            }
            else if (detail.Booking.Status == "Confirmed" && reservedStatus != null)
            {
                toRoom.StatusId = reservedStatus.StatusId;
            }

            // Update fromRoom status (set to Available if no other active booking)
            var fromRoom = await _db.TblRooms.FirstOrDefaultAsync(r => r.RoomId == fromRoomId);
            if (fromRoom != null && availableStatus != null)
            {
                bool anotherActiveBooking = await _db.TblBookingDetails.AnyAsync(d =>
                    d.BookingDetailId != detail.BookingDetailId &&
                    d.RoomId == fromRoomId &&
                    d.Booking != null &&
                    d.Booking.Status != "Cancelled" &&
                    d.Booking.Status != "CheckedOut" &&
                    d.CheckInDateTime < DateTime.Now &&
                    d.CheckOutDateTime > DateTime.Now);

                if (!anotherActiveBooking)
                {
                    fromRoom.StatusId = availableStatus.StatusId;
                }
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Room transferred from room {fromRoom?.RoomNo ?? fromRoomId.ToString()} to {toRoom.RoomNo} successfully.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Room transfer failed: {ex.Message}");
        }
    }
}
