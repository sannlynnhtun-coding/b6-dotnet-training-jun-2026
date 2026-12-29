using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingMvc.Web.Services;

public class RoomPrice_service
{
    private readonly AppDbContext _context;

    public RoomPrice_service(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<TblRoomPrice>> GetPriceAsync()
    {
        return await _context.TblRoomPrices
            .Include(x => x.RoomType)
            .Include(x => x.TblRoomPriceDetails)
            .OrderByDescending(x => x.EffectiveDate)
            .ToListAsync();
    }

    public async Task<TblRoomPrice?> GetPriceAsync(int id)
    {
        return await _context.TblRoomPrices
            .Include(x => x.RoomType)
            .Include(x => x.TblRoomPriceDetails)
            .FirstOrDefaultAsync(x => x.RoomPriceId == id);
    }

    public async Task<List<TblRoomType>> GetRoomTypesAsync()
    {
        return await _context.TblRoomTypes
            .Where(x => x.Status)
            .OrderBy(x => x.RoomTypeName)
            .ToListAsync();
    }

    public async Task<RoomPriceIndexViewModel> GetIndexViewModelAsync(
        int? roomTypeId = null,
        string? pricingType = null,
        string? effectiveDate = null,
        string? status = null)
    {
        var query = _context.TblRoomPrices
            .Include(x => x.RoomType)
            .Include(x => x.TblRoomPriceDetails)
            .AsNoTracking();

        // Calculate all statistics before filtering
        var allPrices = await query.ToListAsync();
        int totalCount = allPrices.Count;
        int nightlyCount = allPrices.Count(p => string.Equals(p.PricingType, "Nightly", StringComparison.OrdinalIgnoreCase));
        int hourlyCount = allPrices.Count(p => string.Equals(p.PricingType, "Hourly", StringComparison.OrdinalIgnoreCase));
        int activeCount = allPrices.Count(p => p.Status);

        // Apply Room Type filter
        if (roomTypeId.HasValue && roomTypeId.Value > 0)
        {
            query = query.Where(p => p.RoomTypeId == roomTypeId.Value);
        }

        // Apply Pricing Type filter
        if (!string.IsNullOrWhiteSpace(pricingType) && pricingType != "All")
        {
            query = query.Where(p => p.PricingType == pricingType);
        }

        // Apply Effective Date filter
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(effectiveDate) && DateOnly.TryParse(effectiveDate, out var dt))
        {
            parsedDate = dt;
            query = query.Where(p => p.EffectiveDate == parsedDate.Value);
        }

        // Apply Status filter
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
        {
            bool isActive = status == "Active";
            query = query.Where(p => p.Status == isActive);
        }

        var list = await query
            .OrderByDescending(p => p.EffectiveDate)
            .ThenBy(p => p.RoomType.RoomTypeName)
            .ToListAsync();

        var items = list.Select(p => new RoomPriceListItemViewModel
        {
            RoomPriceId = p.RoomPriceId,
            RoomTypeId = p.RoomTypeId,
            RoomTypeName = p.RoomType?.RoomTypeName ?? "-",
            PriceName = p.PriceName,
            PricingType = string.IsNullOrWhiteSpace(p.PricingType) ? "Nightly" : p.PricingType,
            EffectiveDate = p.EffectiveDate,
            NightlyRate = p.NightlyRate ?? p.TblRoomPriceDetails.Where(d => d.Status).OrderBy(d => d.Price).Select(d => (decimal?)d.Price).FirstOrDefault(),
            HourlyRate = p.HourlyRate,
            CheckInTime = p.CheckInTime,
            CheckOutTime = p.CheckOutTime,
            Status = p.Status,
            SlotCount = p.TblRoomPriceDetails.Count,
            SlotSummaries = p.TblRoomPriceDetails
                .Select(d => $"{(string.IsNullOrWhiteSpace(d.SlotName) ? d.StartTime.ToString("HH:mm") + " - " + d.EndTime.ToString("HH:mm") : d.SlotName)}: {d.Price:N0} MMK")
                .ToList()
        }).ToList();

        var roomTypes = await GetRoomTypesAsync();

        return new RoomPriceIndexViewModel
        {
            Prices = items,
            FilterRoomTypeId = roomTypeId,
            FilterPricingType = string.IsNullOrWhiteSpace(pricingType) ? "All" : pricingType,
            FilterEffectiveDate = effectiveDate,
            FilterStatus = string.IsNullOrWhiteSpace(status) ? "All" : status,
            TotalCount = totalCount,
            NightlyCount = nightlyCount,
            HourlyCount = hourlyCount,
            ActiveCount = activeCount,
            RoomTypeList = roomTypes.Select(r => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = r.RoomTypeId.ToString(),
                Text = r.RoomTypeName
            }).ToList()
        };
    }

    public async Task<bool> CheckDuplicateActivePriceAsync(
        int roomTypeId,
        string pricingType,
        DateOnly effectiveDate,
        int? excludeId = null)
    {
        return await _context.TblRoomPrices
            .AnyAsync(p =>
                p.RoomTypeId == roomTypeId &&
                p.PricingType == pricingType &&
                p.EffectiveDate == effectiveDate &&
                p.Status &&
                (!excludeId.HasValue || p.RoomPriceId != excludeId.Value));
    }

    public async Task AddPriceAsync(TblRoomPrice price)
    {
        _context.TblRoomPrices.Add(price);
        await _context.SaveChangesAsync();
    }

    public async Task<int> SaveFormViewModelAsync(RoomPriceFormViewModel model)
    {
        // 1. Validation
        if (model.RoomTypeId <= 0)
            throw new ArgumentException("Please select a valid Room Type.");

        if (string.IsNullOrWhiteSpace(model.PriceName))
            throw new ArgumentException("Price Name is required.");

        model.PricingType = model.PricingType == "Hourly" ? "Hourly" : "Nightly";

        if (model.PricingType == "Nightly")
        {
            if (!model.NightlyRate.HasValue || model.NightlyRate.Value <= 0)
                throw new ArgumentException("Nightly Rate must be greater than zero for Nightly Pricing.");
        }
        else // Hourly
        {
            if ((!model.HourlyRate.HasValue || model.HourlyRate.Value <= 0) && (!model.Slots.Any(s => s.Price > 0)))
                throw new ArgumentException("Please configure an Hourly Rate or at least one hourly time slot.");
        }

        // Parse Check-in and Check-out Times
        TimeOnly checkIn = TimeOnly.Parse("14:00");
        if (!string.IsNullOrWhiteSpace(model.CheckInTimeString) && TimeOnly.TryParse(model.CheckInTimeString, out var cin))
            checkIn = cin;

        TimeOnly checkOut = TimeOnly.Parse("12:00");
        if (!string.IsNullOrWhiteSpace(model.CheckOutTimeString) && TimeOnly.TryParse(model.CheckOutTimeString, out var cout))
            checkOut = cout;

        // Check for duplicates if activating
        if (model.Status)
        {
            bool duplicate = await CheckDuplicateActivePriceAsync(model.RoomTypeId, model.PricingType, model.EffectiveDate, model.RoomPriceId > 0 ? model.RoomPriceId : null);
            if (duplicate)
            {
                throw new InvalidOperationException($"An active {model.PricingType} pricing schedule already exists for this room type on {model.EffectiveDate:yyyy-MM-dd}. Please inactivate the existing one or choose a different date.");
            }
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            TblRoomPrice priceEntity;

            if (model.RoomPriceId > 0)
            {
                // Update
                var existing = await _context.TblRoomPrices
                    .Include(p => p.TblRoomPriceDetails)
                    .FirstOrDefaultAsync(p => p.RoomPriceId == model.RoomPriceId);

                if (existing == null)
                    throw new KeyNotFoundException("Room price not found.");

                existing.RoomTypeId = model.RoomTypeId;
                existing.PriceName = model.PriceName.Trim();
                existing.PricingType = model.PricingType;
                existing.EffectiveDate = model.EffectiveDate;
                existing.NightlyRate = model.NightlyRate;
                existing.HourlyRate = model.HourlyRate;
                existing.CheckInTime = checkIn;
                existing.CheckOutTime = checkOut;
                existing.Status = model.Status;

                priceEntity = existing;

                // Sync slots: remove deleted ones, update existing, add new
                var submittedDetailIds = model.Slots
                    .Where(s => s.RoomPriceDetailId > 0)
                    .Select(s => s.RoomPriceDetailId)
                    .ToHashSet();

                var toRemove = existing.TblRoomPriceDetails
                    .Where(d => !submittedDetailIds.Contains(d.RoomPriceDetailId))
                    .ToList();

                _context.TblRoomPriceDetails.RemoveRange(toRemove);

                foreach (var slot in model.Slots)
                {
                    TimeOnly slotStart = TimeOnly.Parse(slot.StartTimeString);
                    TimeOnly slotEnd = TimeOnly.Parse(slot.EndTimeString);

                    if (slotStart == slotEnd)
                        throw new ArgumentException($"Slot '{slot.SlotName}': Start time and end time cannot be the same.");

                    int duration = slot.DurationHours ?? (slotEnd > slotStart ? (slotEnd.Hour - slotStart.Hour) : (24 - slotStart.Hour + slotEnd.Hour));
                    if (duration <= 0) duration = 1;

                    if (slot.RoomPriceDetailId > 0)
                    {
                        var detail = existing.TblRoomPriceDetails.FirstOrDefault(d => d.RoomPriceDetailId == slot.RoomPriceDetailId);
                        if (detail != null)
                        {
                            detail.SlotName = slot.SlotName?.Trim() ?? $"{slotStart:HH:mm} - {slotEnd:HH:mm}";
                            detail.StartTime = slotStart;
                            detail.EndTime = slotEnd;
                            detail.DurationHours = duration;
                            detail.Price = slot.Price;
                            detail.Status = slot.Status;
                        }
                    }
                    else
                    {
                        existing.TblRoomPriceDetails.Add(new TblRoomPriceDetail
                        {
                            RoomPriceId = existing.RoomPriceId,
                            SlotName = slot.SlotName?.Trim() ?? $"{slotStart:HH:mm} - {slotEnd:HH:mm}",
                            StartTime = slotStart,
                            EndTime = slotEnd,
                            DurationHours = duration,
                            Price = slot.Price,
                            Status = slot.Status
                        });
                    }
                }
            }
            else
            {
                // Create
                priceEntity = new TblRoomPrice
                {
                    RoomTypeId = model.RoomTypeId,
                    PriceName = model.PriceName.Trim(),
                    PricingType = model.PricingType,
                    EffectiveDate = model.EffectiveDate,
                    NightlyRate = model.NightlyRate,
                    HourlyRate = model.HourlyRate,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    Status = model.Status
                };

                _context.TblRoomPrices.Add(priceEntity);
                await _context.SaveChangesAsync();

                // If Nightly and no detail slots were manually added, add default standard night slot
                if (model.PricingType == "Nightly" && !model.Slots.Any() && model.NightlyRate.HasValue)
                {
                    priceEntity.TblRoomPriceDetails.Add(new TblRoomPriceDetail
                    {
                        RoomPriceId = priceEntity.RoomPriceId,
                        SlotName = "Standard Night",
                        StartTime = checkIn,
                        EndTime = checkOut,
                        DurationHours = 22,
                        Price = model.NightlyRate.Value,
                        Status = true
                    });
                }
                else
                {
                    foreach (var slot in model.Slots)
                    {
                        TimeOnly slotStart = TimeOnly.Parse(slot.StartTimeString);
                        TimeOnly slotEnd = TimeOnly.Parse(slot.EndTimeString);

                        if (slotStart == slotEnd)
                            throw new ArgumentException($"Slot '{slot.SlotName}': Start time and end time cannot be the same.");

                        int duration = slot.DurationHours ?? (slotEnd > slotStart ? (slotEnd.Hour - slotStart.Hour) : (24 - slotStart.Hour + slotEnd.Hour));
                        if (duration <= 0) duration = 1;

                        priceEntity.TblRoomPriceDetails.Add(new TblRoomPriceDetail
                        {
                            RoomPriceId = priceEntity.RoomPriceId,
                            SlotName = slot.SlotName?.Trim() ?? $"{slotStart:HH:mm} - {slotEnd:HH:mm}",
                            StartTime = slotStart,
                            EndTime = slotEnd,
                            DurationHours = duration,
                            Price = slot.Price,
                            Status = slot.Status
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return priceEntity.RoomPriceId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<RoomPriceFormViewModel?> GetFormViewModelAsync(int id)
    {
        var price = await GetPriceAsync(id);
        if (price == null) return null;

        var roomTypes = await GetRoomTypesAsync();

        return new RoomPriceFormViewModel
        {
            RoomPriceId = price.RoomPriceId,
            RoomTypeId = price.RoomTypeId,
            PriceName = price.PriceName,
            EffectiveDate = price.EffectiveDate,
            PricingType = string.IsNullOrWhiteSpace(price.PricingType) ? (price.HourlyRate.HasValue ? "Hourly" : "Nightly") : price.PricingType,
            NightlyRate = price.NightlyRate ?? price.TblRoomPriceDetails.OrderBy(d => d.Price).Select(d => (decimal?)d.Price).FirstOrDefault(),
            HourlyRate = price.HourlyRate,
            CheckInTimeString = price.CheckInTime?.ToString("HH:mm") ?? "14:00",
            CheckOutTimeString = price.CheckOutTime?.ToString("HH:mm") ?? "12:00",
            Status = price.Status,
            Slots = price.TblRoomPriceDetails.Select(d => new RoomPriceSlotItemViewModel
            {
                RoomPriceDetailId = d.RoomPriceDetailId,
                SlotName = d.SlotName,
                StartTimeString = d.StartTime.ToString("HH:mm"),
                EndTimeString = d.EndTime.ToString("HH:mm"),
                DurationHours = d.DurationHours,
                Price = d.Price,
                Status = d.Status
            }).ToList(),
            RoomTypeList = roomTypes.Select(r => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = r.RoomTypeId.ToString(),
                Text = r.RoomTypeName
            }).ToList()
        };
    }

    public async Task UpdatePriceAsync(TblRoomPrice price)
    {
        var existing = await _context.TblRoomPrices.FindAsync(price.RoomPriceId);
        if (existing == null)
            throw new Exception("Room Price not found");

        existing.RoomTypeId = price.RoomTypeId;
        existing.PriceName = price.PriceName;
        existing.PricingType = price.PricingType;
        existing.EffectiveDate = price.EffectiveDate;
        existing.Status = price.Status;
        existing.NightlyRate = price.NightlyRate;
        existing.HourlyRate = price.HourlyRate;
        existing.CheckInTime = price.CheckInTime;
        existing.CheckOutTime = price.CheckOutTime;

        await _context.SaveChangesAsync();
    }

    public async Task DeletePriceAsync(int id)
    {
        var price = await _context.TblRoomPrices.FindAsync(id);
        if (price == null)
            throw new Exception("Room Price not found");

        _context.TblRoomPrices.Remove(price);
        await _context.SaveChangesAsync();
    }

    public async Task<List<TblRoomPriceDetail>> GetDetailsAsync(int priceId)
    {
        return await _context.TblRoomPriceDetails
            .Include(x => x.RoomPrice)
            .Where(x => x.RoomPriceId == priceId)
            .OrderBy(x => x.StartTime)
            .ToListAsync();
    }

    public async Task<TblRoomPriceDetail?> GetDetailAsync(int id)
    {
        return await _context.TblRoomPriceDetails
            .Include(x => x.RoomPrice)
            .FirstOrDefaultAsync(x => x.RoomPriceDetailId == id);
    }

    public async Task AddDetailAsync(TblRoomPriceDetail detail)
    {
        if (detail.EndTime == detail.StartTime)
            throw new InvalidOperationException("Start time and end time cannot be the same.");

        if (detail.Price <= 0)
            throw new InvalidOperationException("Price must be greater than zero.");

        if (detail.DurationHours == null || detail.DurationHours <= 0)
        {
            detail.DurationHours = detail.EndTime > detail.StartTime
                ? (detail.EndTime.Hour - detail.StartTime.Hour)
                : (24 - detail.StartTime.Hour + detail.EndTime.Hour);
        }

        _context.TblRoomPriceDetails.Add(detail);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateDetailAsync(TblRoomPriceDetail detail)
    {
        var existing = await _context.TblRoomPriceDetails.FindAsync(detail.RoomPriceDetailId);
        if (existing == null)
            throw new Exception("Room Price Detail not found");

        if (detail.EndTime == detail.StartTime)
            throw new InvalidOperationException("Start time and end time cannot be the same.");

        if (detail.Price <= 0)
            throw new InvalidOperationException("Price must be greater than zero.");

        existing.SlotName = detail.SlotName;
        existing.StartTime = detail.StartTime;
        existing.EndTime = detail.EndTime;
        existing.DurationHours = detail.DurationHours;
        existing.Price = detail.Price;
        existing.Status = detail.Status;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteDetailAsync(int id)
    {
        var detail = await _context.TblRoomPriceDetails.FindAsync(id);
        if (detail == null)
            throw new KeyNotFoundException("Room Price Detail not found.");

        _context.TblRoomPriceDetails.Remove(detail);
        await _context.SaveChangesAsync();
    }
}
