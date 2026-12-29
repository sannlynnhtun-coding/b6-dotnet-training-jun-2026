using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingMvc.Web.Services;

public class GuestRequest_Service
{
    private readonly AppDbContext _db;

    public GuestRequest_Service(AppDbContext db)
    {
        _db = db;
    }

    // ─────────────────────────────────────────────
    // Index & Filter Queries
    // ─────────────────────────────────────────────
    public async Task<GuestRequestIndexViewModel> GetIndexAsync(
        string? keyword = null,
        string? type = null,
        string? status = null,
        string? date = null)
    {
        var query = _db.TblGuestRequests
            .Include(r => r.Booking)
                .ThenInclude(b => b.Customer)
            .Include(r => r.Booking)
                .ThenInclude(b => b.TblBookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.TblGuestRequestItems)
            .AsNoTracking();

        // Calculate metrics on all requests before filters
        var allRequests = await query.ToListAsync();
        int total = allRequests.Count;
        int pending = allRequests.Count(r => r.Status == "Pending");
        int inProgress = allRequests.Count(r => r.Status == "In Progress" || r.Status == "Approved");
        int completed = allRequests.Count(r => r.Status == "Completed");
        decimal totalApprovedRevenue = allRequests
            .Where(r => r.Status == "Approved" || r.Status == "Completed" || r.Status == "In Progress")
            .Sum(r => r.TotalAmount);

        // Apply Search Keyword (BookingNo, RequestNo, Customer Name, RoomNo)
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(r =>
                r.RequestNo.ToLower().Contains(kw) ||
                (r.Booking.BookingNo != null && r.Booking.BookingNo.ToLower().Contains(kw)) ||
                (r.Booking.Customer != null && r.Booking.Customer.Name != null && r.Booking.Customer.Name.ToLower().Contains(kw)) ||
                r.Booking.TblBookingDetails.Any(d => d.Room != null && d.Room.RoomNo.ToLower().Contains(kw)));
        }

        // Apply Request Type Filter
        if (!string.IsNullOrWhiteSpace(type) && type != "All")
        {
            query = query.Where(r => r.RequestType == type);
        }

        // Apply Status Filter
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            query = query.Where(r => r.Status == status);
        }

        // Apply Date Filter
        if (!string.IsNullOrWhiteSpace(date) && DateOnly.TryParse(date, out var parsedDate))
        {
            var startOfDay = parsedDate.ToDateTime(TimeOnly.MinValue);
            var endOfDay = parsedDate.ToDateTime(TimeOnly.MaxValue);
            query = query.Where(r => r.RequestDate >= startOfDay && r.RequestDate <= endOfDay);
        }

        var list = await query
            .OrderByDescending(r => r.RequestDate)
            .ThenByDescending(r => r.GuestRequestId)
            .ToListAsync();

        var items = list.Select(r =>
        {
            var detail = r.Booking?.TblBookingDetails.FirstOrDefault();
            return new GuestRequestListItemViewModel
            {
                GuestRequestId = r.GuestRequestId,
                RequestNo = r.RequestNo,
                BookingId = r.BookingId,
                BookingNo = r.Booking?.BookingNo ?? $"BK-{r.BookingId}",
                CustomerName = r.Booking?.Customer?.Name ?? "Unknown",
                CustomerPhone = r.Booking?.Customer?.Phone ?? "-",
                RoomNumber = detail?.Room?.RoomNo ?? "-",
                RoomTypeName = detail?.Room?.RoomType?.RoomTypeName ?? "-",
                RequestType = r.RequestType,
                RequestDate = r.RequestDate,
                Status = r.Status,
                ServiceTotal = r.ServiceTotal,
                ExtraBedTotal = r.ExtraBedTotal,
                TotalAmount = r.TotalAmount,
                ServiceItemCount = r.TblGuestRequestItems.Count(i => i.ItemType == "Service"),
                ExtraBedItemCount = r.TblGuestRequestItems.Count(i => i.ItemType == "ExtraBed")
            };
        }).ToList();

        return new GuestRequestIndexViewModel
        {
            Requests = items,
            SearchKeyword = keyword,
            FilterType = string.IsNullOrWhiteSpace(type) ? "All" : type,
            FilterStatus = string.IsNullOrWhiteSpace(status) ? "All" : status,
            FilterDate = date,
            TotalRequests = total,
            PendingCount = pending,
            InProgressCount = inProgress,
            CompletedCount = completed,
            TotalApprovedRevenue = totalApprovedRevenue
        };
    }

    // ─────────────────────────────────────────────
    // Eligible Bookings & Catalog Options
    // ─────────────────────────────────────────────
    public async Task<List<SelectListItem>> GetEligibleBookingsAsync()
    {
        // Eligible bookings: CheckedIn or Confirmed (currently active guests), not Cancelled or CheckedOut
        var eligible = await _db.TblBookings
            .Include(b => b.Customer)
            .Include(b => b.TblBookingDetails)
                .ThenInclude(d => d.Room)
            .Where(b => b.Status == "CheckedIn" || b.Status == "Confirmed")
            .OrderByDescending(b => b.BookingDate)
            .ToListAsync();

        return eligible.Select(b =>
        {
            var room = b.TblBookingDetails.FirstOrDefault()?.Room?.RoomNo ?? "Room N/A";
            return new SelectListItem
            {
                Value = b.BookingId.ToString(),
                Text = $"{b.BookingNo} — {b.Customer?.Name} (Room {room}) [{b.Status}]"
            };
        }).ToList();
    }

    public async Task<List<ServiceCatalogOptionViewModel>> GetAvailableServicesAsync()
    {
        return await _db.TblServices
            .Include(s => s.ServiceCategory)
            .Where(s => s.Status)
            .OrderBy(s => s.ServiceName)
            .Select(s => new ServiceCatalogOptionViewModel
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName,
                CategoryName = s.ServiceCategory != null ? s.ServiceCategory.CategoryName : "General",
                Price = s.Price
            })
            .ToListAsync();
    }

    public async Task<decimal> GetExtraBedRateAsync(int roomTypeId, DateOnly date)
    {
        var price = await _db.TblExtraBedPrices
            .Where(x => x.RoomTypeId == roomTypeId && x.Status && x.EffectiveDate <= date)
            .OrderByDescending(x => x.EffectiveDate)
            .Select(x => (decimal?)x.Price)
            .FirstOrDefaultAsync();

        return price ?? 10000m; // Fallback standard rate
    }

    public async Task<GuestRequestCreateViewModel?> GetBookingSummaryForRequestAsync(int bookingId)
    {
        var booking = await _db.TblBookings
            .Include(b => b.Customer)
            .Include(b => b.TblBookingDetails)
                .ThenInclude(d => d.Room)
                    .ThenInclude(r => r!.RoomType)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null) return null;

        var detail = booking.TblBookingDetails.FirstOrDefault();
        var roomTypeId = detail?.Room?.RoomTypeId ?? 0;
        var checkInDate = detail != null ? DateOnly.FromDateTime(detail.CheckInDateTime) : DateOnly.FromDateTime(DateTime.Today);
        var extraBedRate = await GetExtraBedRateAsync(roomTypeId, checkInDate);

        return new GuestRequestCreateViewModel
        {
            BookingId = booking.BookingId,
            BookingNo = booking.BookingNo ?? $"BK-{booking.BookingId}",
            CustomerName = booking.Customer?.Name ?? "Unknown",
            CustomerPhone = booking.Customer?.Phone ?? "-",
            RoomNumber = detail?.Room?.RoomNo ?? "-",
            RoomTypeName = detail?.Room?.RoomType?.RoomTypeName ?? "-",
            CheckInDateTime = detail?.CheckInDateTime,
            CheckOutDateTime = detail?.CheckOutDateTime,
            BookingStatus = booking.Status ?? "-",
            ConfiguredExtraBedRate = extraBedRate,
            RequestDate = DateTime.Now
        };
    }

    // ─────────────────────────────────────────────
    // Create Request (Transactional, Server-Authoritative)
    // ─────────────────────────────────────────────
    public async Task<int> CreateRequestAsync(GuestRequestCreateViewModel model, string? staffUsername)
    {
        if (model.BookingId <= 0)
            throw new ArgumentException("Please select an existing booking.");

        var booking = await _db.TblBookings
            .Include(b => b.TblBookingDetails)
                .ThenInclude(d => d.Room)
            .FirstOrDefaultAsync(b => b.BookingId == model.BookingId);

        if (booking == null)
            throw new KeyNotFoundException("The selected booking does not exist.");

        if (booking.Status == "Cancelled" || booking.Status == "CheckedOut")
            throw new InvalidOperationException($"Cannot create a request for a {booking.Status} booking.");

        var detail = booking.TblBookingDetails.FirstOrDefault();
        int roomTypeId = detail?.Room?.RoomTypeId ?? 0;
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        decimal configuredExtraBedRate = await GetExtraBedRateAsync(roomTypeId, today);

        // Fetch service catalog prices from database (do not trust client)
        var submittedServiceIds = model.Services.Where(s => s.ServiceId > 0 && s.Qty > 0).Select(s => s.ServiceId).Distinct().ToList();
        var dbServices = await _db.TblServices
            .Where(s => submittedServiceIds.Contains(s.ServiceId) && s.Status)
            .ToDictionaryAsync(s => s.ServiceId, s => s);

        decimal serviceTotal = 0m;
        decimal extraBedTotal = 0m;
        var itemsToSave = new List<TblGuestRequestItem>();

        // 1. Process Services
        foreach (var svc in model.Services.Where(s => s.ServiceId > 0 && s.Qty > 0))
        {
            if (!dbServices.TryGetValue(svc.ServiceId, out var catalogSvc))
                continue;

            decimal lineTotal = svc.Qty * catalogSvc.Price;
            serviceTotal += lineTotal;

            itemsToSave.Add(new TblGuestRequestItem
            {
                ItemType = "Service",
                ServiceId = catalogSvc.ServiceId,
                ItemName = catalogSvc.ServiceName,
                Qty = svc.Qty,
                UnitPrice = catalogSvc.Price,
                TotalAmount = lineTotal,
                Notes = svc.Notes?.Trim(),
                CreatedDate = DateTime.Now
            });
        }

        // 2. Process Extra Beds
        foreach (var bed in model.ExtraBeds.Where(b => b.Qty > 0))
        {
            if (bed.EndDate <= bed.StartDate)
                throw new ArgumentException("Extra bed end date must be after start date.");

            int nights = Math.Max(1, (bed.EndDate.ToDateTime(TimeOnly.MinValue) - bed.StartDate.ToDateTime(TimeOnly.MinValue)).Days);
            decimal lineTotal = bed.Qty * configuredExtraBedRate * nights;
            extraBedTotal += lineTotal;

            itemsToSave.Add(new TblGuestRequestItem
            {
                ItemType = "ExtraBed",
                ItemName = $"Extra Bed ({bed.Qty} bed{(bed.Qty > 1 ? "s" : "")} × {nights} night{(nights > 1 ? "s" : "")})",
                Qty = bed.Qty,
                UnitPrice = configuredExtraBedRate,
                StartDate = bed.StartDate,
                EndDate = bed.EndDate,
                BillableNights = nights,
                TotalAmount = lineTotal,
                Notes = bed.Notes?.Trim(),
                CreatedDate = DateTime.Now
            });
        }

        if (itemsToSave.Count == 0)
            throw new ArgumentException("Please add at least one service or extra bed item.");

        string requestType = "Service";
        if (serviceTotal > 0 && extraBedTotal > 0) requestType = "Both";
        else if (extraBedTotal > 0) requestType = "ExtraBed";

        string requestNo = $"REQ-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var request = new TblGuestRequest
            {
                RequestNo = requestNo,
                BookingId = model.BookingId,
                RequestType = requestType,
                RequestDate = model.RequestDate > DateTime.MinValue ? model.RequestDate : DateTime.Now,
                Status = "Pending",
                ServiceTotal = serviceTotal,
                ExtraBedTotal = extraBedTotal,
                TotalAmount = serviceTotal + extraBedTotal,
                Remarks = model.Remarks?.Trim(),
                ApprovedBy = null,
                ApprovedDate = null,
                CreatedDate = DateTime.Now
            };

            _db.TblGuestRequests.Add(request);
            await _db.SaveChangesAsync();

            foreach (var item in itemsToSave)
            {
                item.GuestRequestId = request.GuestRequestId;
                _db.TblGuestRequestItems.Add(item);
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return request.GuestRequestId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ─────────────────────────────────────────────
    // Details View
    // ─────────────────────────────────────────────
    public async Task<GuestRequestDetailsViewModel?> GetDetailsAsync(int id)
    {
        var request = await _db.TblGuestRequests
            .Include(r => r.Booking)
                .ThenInclude(b => b.Customer)
            .Include(r => r.Booking)
                .ThenInclude(b => b.TblBookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(rm => rm!.RoomType)
            .Include(r => r.Booking)
                .ThenInclude(b => b.TblBookingServices)
            .Include(r => r.Booking)
                .ThenInclude(b => b.TblPayments)
            .Include(r => r.TblGuestRequestItems)
            .FirstOrDefaultAsync(r => r.GuestRequestId == id);

        if (request == null) return null;

        var detail = request.Booking?.TblBookingDetails.FirstOrDefault();
        decimal initialRoomPrice = detail?.TotalRoomPrice ?? 0m;

        // Approved extra charges across all approved requests for this booking
        var approvedRequests = await _db.TblGuestRequests
            .Where(r => r.BookingId == request.BookingId && (r.Status == "Approved" || r.Status == "Completed" || r.Status == "In Progress"))
            .ToListAsync();

        decimal approvedAdditional = approvedRequests.Sum(r => r.TotalAmount);
        decimal initialBookingServices = request.Booking?.TblBookingServices
            .Where(s => s.GuestRequestId == null)
            .Sum(s => s.TotalAmount) ?? 0m;

        decimal grandTotal = initialRoomPrice + initialBookingServices + approvedAdditional;
        decimal paidAmount = request.Booking?.TblPayments
            .Where(p => p.PaymentStatus != "Refunded")
            .Sum(p => p.Amount) ?? 0m;

        decimal balance = grandTotal - paidAmount;
        if (balance < 0) balance = 0;

        return new GuestRequestDetailsViewModel
        {
            GuestRequestId = request.GuestRequestId,
            RequestNo = request.RequestNo,
            RequestDate = request.RequestDate,
            RequestType = request.RequestType,
            Status = request.Status,
            Remarks = request.Remarks,
            ApprovedBy = request.ApprovedBy,
            ApprovedDate = request.ApprovedDate,

            BookingId = request.BookingId,
            BookingNo = request.Booking?.BookingNo ?? $"BK-{request.BookingId}",
            CustomerName = request.Booking?.Customer?.Name ?? "Unknown",
            CustomerPhone = request.Booking?.Customer?.Phone ?? "-",
            CustomerEmail = request.Booking?.Customer?.Email ?? "-",
            RoomNumber = detail?.Room?.RoomNo ?? "-",
            RoomTypeName = detail?.Room?.RoomType?.RoomTypeName ?? "-",
            CheckInDateTime = detail?.CheckInDateTime ?? DateTime.MinValue,
            CheckOutDateTime = detail?.CheckOutDateTime ?? DateTime.MinValue,
            BookingStatus = request.Booking?.Status ?? "-",

            ServiceTotal = request.ServiceTotal,
            ExtraBedTotal = request.ExtraBedTotal,
            TotalAmount = request.TotalAmount,

            BookingInitialRoomPrice = initialRoomPrice,
            BookingTotalApprovedRequests = approvedAdditional,
            BookingGrandTotal = grandTotal,
            BookingPaidAmount = paidAmount,
            BookingBalanceAmount = balance,

            Items = request.TblGuestRequestItems.Select(i => new GuestRequestItemViewModel
            {
                GuestRequestItemId = i.GuestRequestItemId,
                ItemType = i.ItemType,
                ItemName = i.ItemName,
                Qty = i.Qty,
                UnitPrice = i.UnitPrice,
                StartDate = i.StartDate,
                EndDate = i.EndDate,
                BillableNights = i.BillableNights,
                TotalAmount = i.TotalAmount,
                Notes = i.Notes
            }).ToList()
        };
    }

    // ─────────────────────────────────────────────
    // Lifecycle Management & Financial Sync
    // ─────────────────────────────────────────────
    public async Task UpdateRequestStatusAsync(int id, string newStatus, string? staffUsername)
    {
        var request = await _db.TblGuestRequests
            .Include(r => r.Booking)
                .ThenInclude(b => b.TblBookingDetails)
            .Include(r => r.TblGuestRequestItems)
            .FirstOrDefaultAsync(r => r.GuestRequestId == id);

        if (request == null)
            throw new KeyNotFoundException("Guest Request not found.");

        if (request.Status == "Completed" && newStatus != "Completed")
            throw new InvalidOperationException("Completed requests cannot be modified.");

        if (request.Status == "Rejected" && newStatus != "Rejected")
            throw new InvalidOperationException("Rejected requests cannot be modified.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            string oldStatus = request.Status;
            request.Status = newStatus;

            if (newStatus == "Approved" || newStatus == "Completed" || newStatus == "In Progress")
            {
                request.ApprovedBy = staffUsername ?? "Staff";
                request.ApprovedDate = DateTime.Now;

                // Sync services into TblBookingService if not already synced
                var serviceItems = request.TblGuestRequestItems.Where(i => i.ItemType == "Service" && i.ServiceId.HasValue).ToList();
                var detailId = request.Booking?.TblBookingDetails.FirstOrDefault()?.BookingDetailId;

                foreach (var item in serviceItems)
                {
                    if (item.BookingServiceId == null)
                    {
                        var bookingSvc = new TblBookingService
                        {
                            BookingId = request.BookingId,
                            BookingDetailId = detailId,
                            ServiceId = item.ServiceId!.Value,
                            Qty = item.Qty,
                            UnitPrice = item.UnitPrice,
                            TotalAmount = item.TotalAmount,
                            ServiceDate = DateTime.Now,
                            GuestRequestId = request.GuestRequestId
                        };

                        _db.TblBookingServices.Add(bookingSvc);
                        await _db.SaveChangesAsync();

                        item.BookingServiceId = bookingSvc.BookingServiceId;
                    }
                }
            }
            else if (newStatus == "Rejected" || newStatus == "Cancelled")
            {
                // Remove synced services from TblBookingService if previously approved
                var syncedServices = await _db.TblBookingServices
                    .Where(s => s.GuestRequestId == request.GuestRequestId)
                    .ToListAsync();

                if (syncedServices.Count > 0)
                {
                    _db.TblBookingServices.RemoveRange(syncedServices);
                }

                foreach (var item in request.TblGuestRequestItems)
                {
                    item.BookingServiceId = null;
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ─────────────────────────────────────────────
    // Query Total Additional Charges for a Booking
    // ─────────────────────────────────────────────
    public async Task<(decimal ServiceTotal, decimal ExtraBedTotal, decimal Total)> GetApprovedAdditionalChargesAsync(int bookingId)
    {
        var approved = await _db.TblGuestRequests
            .Where(r => r.BookingId == bookingId && (r.Status == "Approved" || r.Status == "Completed" || r.Status == "In Progress"))
            .ToListAsync();

        decimal svc = approved.Sum(r => r.ServiceTotal);
        decimal bed = approved.Sum(r => r.ExtraBedTotal);
        return (svc, bed, svc + bed);
    }

    // ─────────────────────────────────────────────
    // All Requests for a Booking (Booking Details Panel)
    // ─────────────────────────────────────────────
    /// <summary>
    /// Returns a lightweight summary list of all Guest Requests for a booking
    /// (all statuses) for display on the Booking Details page.
    /// </summary>
    public async Task<List<GuestRequestSummaryItemViewModel>> GetRequestsForBookingAsync(int bookingId)
    {
        var requests = await _db.TblGuestRequests
            .Where(r => r.BookingId == bookingId)
            .OrderByDescending(r => r.RequestDate)
            .AsNoTracking()
            .ToListAsync();

        return requests.Select(r => new GuestRequestSummaryItemViewModel
        {
            GuestRequestId = r.GuestRequestId,
            RequestNo      = r.RequestNo,
            RequestDate    = r.RequestDate,
            RequestType    = r.RequestType,
            Status         = r.Status,
            ServiceTotal   = r.ServiceTotal,
            ExtraBedTotal  = r.ExtraBedTotal,
            TotalAmount    = r.TotalAmount
        }).ToList();
    }
}
