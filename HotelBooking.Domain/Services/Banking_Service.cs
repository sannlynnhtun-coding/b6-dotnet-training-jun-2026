using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelBookingMvc.Web.Services;

public class Banking_Service
{
    private readonly AppDbContext _db;

    public Banking_Service(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<TblBanking>> GetBankingsAsync()
    {
        return await _db.TblBankings
            .OrderByDescending(b => b.BankingId)
            .ToListAsync();
    }

    public async Task<List<TblBanking>> GetActiveBankingsAsync()
    {
        return await _db.TblBankings
            .Where(b => b.Status)
            .OrderBy(b => b.BankName)
            .ToListAsync();
    }

    public async Task<TblBanking?> GetBankingByIdAsync(int id)
    {
        return await _db.TblBankings
            .FirstOrDefaultAsync(b => b.BankingId == id);
    }

    public async Task<bool> CreateBankingAsync(TblBanking banking)
    {
        try
        {
            banking.CreatedDate = DateTime.Now;
            _db.TblBankings.Add(banking);
            await _db.SaveChangesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UpdateBankingAsync(TblBanking banking)
    {
        try
        {
            var existing = await _db.TblBankings.FindAsync(banking.BankingId);
            if (existing == null) return false;

            existing.BankName = banking.BankName;
            existing.AccountName = banking.AccountName;
            existing.AccountNumber = banking.AccountNumber;
            existing.BranchName = banking.BranchName;
            existing.AccountType = banking.AccountType;
            existing.Description = banking.Description;
            existing.Status = banking.Status;

            await _db.SaveChangesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteBankingAsync(int id)
    {
        try
        {
            var banking = await _db.TblBankings.FindAsync(id);
            if (banking == null) return false;

            // Check if referenced by payments
            bool hasPayments = await _db.TblPayments.AnyAsync(p => p.BankingId == id);
            if (hasPayments)
            {
                // Soft delete by deactivating if used
                banking.Status = false;
            }
            else
            {
                _db.TblBankings.Remove(banking);
            }

            await _db.SaveChangesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
