using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.Services;
using Microsoft.AspNetCore.Mvc;


namespace HotelBookingMvc.Web.Controllers;
public class BankingController : Controller
{
    private readonly Banking_Service _bankingService;

    public BankingController(Banking_Service bankingService)
    {
        _bankingService = bankingService;
    }

    // GET: /Banking
    public async Task<IActionResult> Index()
    {
        var bankings = await _bankingService.GetBankingsAsync();
        return View(bankings);
    }

    // GET: /Banking/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View(new TblBanking { Status = true });
    }

    // POST: /Banking/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TblBanking banking)
    {
        ModelState.Remove(nameof(banking.TblPayments));

        if (!ModelState.IsValid)
        {
            return View(banking);
        }

        var result = await _bankingService.CreateBankingAsync(banking);
        if (!result)
        {
            TempData["Error"] = "Unable to create bank account.";
            return View(banking);
        }

        TempData["Success"] = "Bank account created successfully!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Banking/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var banking = await _bankingService.GetBankingByIdAsync(id);
        if (banking == null)
        {
            TempData["Error"] = "Bank account not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(banking);
    }

    // POST: /Banking/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(TblBanking banking)
    {
        ModelState.Remove(nameof(banking.TblPayments));

        if (!ModelState.IsValid)
        {
            return View(banking);
        }

        var result = await _bankingService.UpdateBankingAsync(banking);
        if (!result)
        {
            TempData["Error"] = "Unable to update bank account.";
            return View(banking);
        }

        TempData["Success"] = "Bank account updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Banking/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _bankingService.DeleteBankingAsync(id);
        if (!result)
        {
            TempData["Error"] = "Bank account could not be deleted.";
        }
        else
        {
            TempData["Success"] = "Bank account deleted or deactivated successfully!";
        }

        return RedirectToAction(nameof(Index));
    }
}
