using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Services;

public class Customer_Service
{
    private readonly AppDbContext _db;
    private readonly ILogger<Customer_Service> _logger;

    public Customer_Service(
        AppDbContext db,
        ILogger<Customer_Service> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Get all customers with portal account information
    public async Task<List<TblCustomer>> GetCustomersAsync()
    {
        return await _db.TblCustomers
            .Include(x => x.CustomerAccount)
            .Include(x => x.TblBookings)
            .AsNoTracking()
            .OrderByDescending(x => x.CustomerId)
            .ToListAsync();
    }

    // Get customer by ID
    public async Task<TblCustomer?> GetCustomerByIdAsync(int id)
    {
        return await _db.TblCustomers
            .Include(x => x.CustomerAccount)
            .FirstOrDefaultAsync(x => x.CustomerId == id);
    }

    // Create customer
    public async Task<(bool Success, string? ErrorMessage)> CreateCustomerAsync(TblCustomer customer)
    {
        try
        {
            // Auto default Name to "Walk-in Customer" if blank
            if (string.IsNullOrWhiteSpace(customer.Name))
            {
                customer.Name = "Walk-in Customer";
            }
            else
            {
                customer.Name = customer.Name.Trim();
            }

            // Ensure empty phone/email/nrc/address are stored as null
            customer.Phone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone.Trim();
            customer.Email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim().ToLowerInvariant();
            customer.Address = string.IsNullOrWhiteSpace(customer.Address) ? null : customer.Address.Trim();
            customer.Nrc = string.IsNullOrWhiteSpace(customer.Nrc) ? null : customer.Nrc.Trim();
            customer.IsActive = true;

            // Check duplicate Email if provided
            if (!string.IsNullOrEmpty(customer.Email))
            {
                bool emailExists = await _db.TblCustomers.AnyAsync(x => x.Email == customer.Email);
                if (emailExists)
                {
                    return (false, $"A customer with email '{customer.Email}' already exists.");
                }
            }

            // Check duplicate Phone if provided (and not walk-in generic)
            if (!string.IsNullOrEmpty(customer.Phone))
            {
                bool phoneExists = await _db.TblCustomers.AnyAsync(x => x.Phone == customer.Phone);
                if (phoneExists)
                {
                    return (false, $"A customer with phone number '{customer.Phone}' already exists.");
                }
            }

            // Generate Customer Code if empty
            if (string.IsNullOrWhiteSpace(customer.CustomerCode))
            {
                int maxId = await _db.TblCustomers
                    .Select(x => (int?)x.CustomerId)
                    .MaxAsync() ?? 0;

                customer.CustomerCode = $"CUST-{(maxId + 1):D4}";
            }

            // Check duplicate Customer Code
            bool codeExists = await _db.TblCustomers
                .AnyAsync(x => x.CustomerCode == customer.CustomerCode);

            if (codeExists)
            {
                customer.CustomerCode = $"CUST-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            }

            customer.CreatedDate = DateTime.Now;

            _db.TblCustomers.Add(customer);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error creating customer. CustomerCode: {CustomerCode}",
                customer.CustomerCode);

            return (false, "An error occurred while creating the customer.");
        }
    }

    // Update customer
    public async Task<(bool Success, string? ErrorMessage)> UpdateCustomerAsync(TblCustomer customer)
    {
        try
        {
            var existingCustomer = await _db.TblCustomers
                .Include(x => x.CustomerAccount)
                .FirstOrDefaultAsync(x => x.CustomerId == customer.CustomerId);

            if (existingCustomer == null)
            {
                return (false, "Customer not found.");
            }

            var normalizedEmail = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim().ToLowerInvariant();
            var normalizedPhone = string.IsNullOrWhiteSpace(customer.Phone) ? null : customer.Phone.Trim();

            // Check duplicate Email across other customers
            if (!string.IsNullOrEmpty(normalizedEmail))
            {
                bool emailExists = await _db.TblCustomers
                    .AnyAsync(x => x.CustomerId != customer.CustomerId && x.Email == normalizedEmail);

                if (emailExists)
                {
                    return (false, $"Another customer is already registered with email '{normalizedEmail}'.");
                }
            }

            // Check duplicate Phone across other customers
            if (!string.IsNullOrEmpty(normalizedPhone))
            {
                bool phoneExists = await _db.TblCustomers
                    .AnyAsync(x => x.CustomerId != customer.CustomerId && x.Phone == normalizedPhone);

                if (phoneExists)
                {
                    return (false, $"Another customer is already registered with phone '{normalizedPhone}'.");
                }
            }

            existingCustomer.Name = string.IsNullOrWhiteSpace(customer.Name) ? "Walk-in Customer" : customer.Name.Trim();
            existingCustomer.Phone = normalizedPhone;
            existingCustomer.Email = normalizedEmail;
            existingCustomer.Address = string.IsNullOrWhiteSpace(customer.Address) ? null : customer.Address.Trim();
            existingCustomer.Nrc = string.IsNullOrWhiteSpace(customer.Nrc) ? null : customer.Nrc.Trim();
            existingCustomer.Gender = customer.Gender;
            existingCustomer.DateOfBirth = customer.DateOfBirth;

            // Synchronize email to linked portal account if it exists
            if (existingCustomer.CustomerAccount != null && normalizedEmail != null)
            {
                existingCustomer.CustomerAccount.Email = normalizedEmail;
                existingCustomer.CustomerAccount.UpdatedDate = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error updating customer. CustomerId: {CustomerId}",
                customer.CustomerId);

            return (false, "An error occurred while updating the customer.");
        }
    }

    // Toggle customer active/inactive status
    public async Task<(bool Success, string? ErrorMessage, bool NewStatus)> ToggleCustomerStatusAsync(int id)
    {
        try
        {
            var customer = await _db.TblCustomers
                .Include(x => x.CustomerAccount)
                .FirstOrDefaultAsync(x => x.CustomerId == id);

            if (customer == null)
            {
                return (false, "Customer not found.", false);
            }

            customer.IsActive = !customer.IsActive;

            // Synchronize status with linked portal account
            if (customer.CustomerAccount != null)
            {
                customer.CustomerAccount.IsActive = customer.IsActive;
                customer.CustomerAccount.UpdatedDate = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            string statusText = customer.IsActive ? "activated" : "deactivated";
            return (true, $"Customer '{customer.Name}' has been successfully {statusText}.", customer.IsActive);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling customer status. CustomerId: {CustomerId}", id);
            return (false, "Failed to update customer status.", false);
        }
    }

    // Delete customer subject to historical transaction checks
    public async Task<(bool Success, string Message)> DeleteCustomerAsync(int id)
    {
        try
        {
            var customer = await _db.TblCustomers
                .Include(x => x.CustomerAccount)
                .FirstOrDefaultAsync(x => x.CustomerId == id);

            if (customer == null)
            {
                return (false, "Customer not found.");
            }

            // Check referential integrity: historical bookings
            bool hasBookings = await _db.TblBookings.AnyAsync(b => b.CustomerId == id);
            if (hasBookings)
            {
                return (false, $"Customer '{customer.Name}' has historical booking records and cannot be permanently deleted. Please deactivate their account instead to preserve audit history.");
            }

            // Check payments
            bool hasPayments = await _db.TblPayments.AnyAsync(p => p.Booking != null && p.Booking.CustomerId == id);
            if (hasPayments)
            {
                return (false, $"Customer '{customer.Name}' has historical payment records and cannot be deleted. Please deactivate their account instead.");
            }

            // Remove linked portal account if any
            if (customer.CustomerAccount != null)
            {
                _db.TblCustomerAccounts.Remove(customer.CustomerAccount);
            }

            _db.TblCustomers.Remove(customer);
            await _db.SaveChangesAsync();

            return (true, $"Customer '{customer.Name}' was deleted successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error deleting customer. CustomerId: {CustomerId}",
                id);

            return (false, "An error occurred while deleting the customer.");
        }
    }
}
