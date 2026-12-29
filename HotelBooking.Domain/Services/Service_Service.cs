using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelBookingMvc.Web.Services;

public class Service_Service
{
    private readonly AppDbContext _db;
    private readonly ILogger<Service_Service> _logger;

    public Service_Service(AppDbContext db, ILogger<Service_Service> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<TblService>> GetServicesAsync()
    {
        return await _db.TblServices
            .Include(x => x.ServiceCategory)
            .OrderBy(x => x.ServiceName)
            .ToListAsync();
    }

    public async Task<TblService?> GetServiceByIdAsync(int id)
    {
        return await _db.TblServices
            .Include(x => x.ServiceCategory)
            .FirstOrDefaultAsync(x => x.ServiceId == id);
    }

    /// <summary>
    /// Creates a new service. Returns (true, null) on success or (false, errorMessage) on failure.
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> CreateServiceAsync(TblService service)
    {
        try
        {
            service.Status = true;
            _db.TblServices.Add(service);
            await _db.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error creating service. ServiceName={ServiceName}, ServiceCategoryId={CategoryId}",
                service.ServiceName, service.ServiceCategoryId);

            string errorMsg = ex.InnerException?.Message ?? ex.Message;
            return (false, errorMsg);
        }
    }

    /// <summary>
    /// Updates an existing service. Preserves ServiceCategoryId and Status
    /// unless the form explicitly submits a valid ServiceCategoryId greater than 0.
    /// Returns (true, null) on success or (false, errorMessage) on failure.
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> UpdateServiceAsync(TblService service)
    {
        try
        {
            var existing = await _db.TblServices
                .FirstOrDefaultAsync(x => x.ServiceId == service.ServiceId);

            if (existing == null)
                return (false, "Service record not found.");

            existing.ServiceName = service.ServiceName;
            existing.Description = service.Description;
            existing.Price = service.Price;

            // Only overwrite category if the form sent a valid id
            if (service.ServiceCategoryId > 0)
                existing.ServiceCategoryId = service.ServiceCategoryId;

            await _db.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error updating service. ServiceId={ServiceId}", service.ServiceId);

            string errorMsg = ex.InnerException?.Message ?? ex.Message;
            return (false, errorMsg);
        }
    }

    /// <summary>
    /// Deletes a service by id.
    /// Returns (true, null) on success or (false, errorMessage) on failure.
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> DeleteServiceAsync(int id)
    {
        try
        {
            var service = await _db.TblServices.FirstOrDefaultAsync(x => x.ServiceId == id);
            if (service == null)
                return (false, "Service record not found.");

            _db.TblServices.Remove(service);
            await _db.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting service. ServiceId={ServiceId}", id);
            string errorMsg = ex.InnerException?.Message ?? ex.Message;
            return (false, errorMsg);
        }
    }
}