using HotelBookingMvc.Web.Services;
using HotelBookingMvc.Web.ViewModels;
using Hotelbooking.Database.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HotelBookingMvc.Web.Controllers;
public class RoomPriceController : Controller
{
    private readonly RoomPrice_service _service;

    public RoomPriceController(RoomPrice_service service)
    {
        _service = service;
    }

    // ─────────────────────────────────────────────
    // Index with Filters & Statistics
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Index(
        int? roomTypeId,
        string? pricingType,
        string? effectiveDate,
        string? status)
    {
        var vm = await _service.GetIndexViewModelAsync(
            roomTypeId,
            pricingType,
            effectiveDate,
            status);

        return View(vm);
    }

    // ─────────────────────────────────────────────
    // Create GET
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Create(string? type)
    {
        var roomTypes = await _service.GetRoomTypesAsync();

        var model = new RoomPriceFormViewModel
        {
            PricingType = string.Equals(type, "Hourly", StringComparison.OrdinalIgnoreCase) ? "Hourly" : "Nightly",
            EffectiveDate = DateOnly.FromDateTime(DateTime.Today),
            CheckInTimeString = "14:00",
            CheckOutTimeString = "12:00",
            Status = true,
            RoomTypeList = roomTypes.Select(r => new SelectListItem
            {
                Value = r.RoomTypeId.ToString(),
                Text = r.RoomTypeName
            }).ToList()
        };

        return View(model);
    }

    // ─────────────────────────────────────────────
    // Create POST
    // ─────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomPriceFormViewModel model)
    {
        ValidatePricingModel(model);

        if (!ModelState.IsValid)
        {
            await PopulateRoomTypesAsync(model);
            return View(model);
        }

        try
        {
            await _service.SaveFormViewModelAsync(model);
            TempData["Success"] = $"{model.PricingType} Room Price created successfully.";
            return RedirectToAction(nameof(Index), new { pricingType = model.PricingType });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateRoomTypesAsync(model);
            return View(model);
        }
    }

    // ─────────────────────────────────────────────
    // Edit GET
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _service.GetFormViewModelAsync(id);
        if (model == null)
            return NotFound();

        return View(model);
    }

    // ─────────────────────────────────────────────
    // Edit POST
    // ─────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomPriceFormViewModel model)
    {
        if (id != model.RoomPriceId)
            return BadRequest();

        ValidatePricingModel(model);

        if (!ModelState.IsValid)
        {
            await PopulateRoomTypesAsync(model);
            return View(model);
        }

        try
        {
            await _service.SaveFormViewModelAsync(model);
            TempData["Success"] = "Room price updated successfully.";
            return RedirectToAction(nameof(Index), new { pricingType = model.PricingType });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await PopulateRoomTypesAsync(model);
            return View(model);
        }
    }

    // ─────────────────────────────────────────────
    // Delete GET & POST
    // ─────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var price = await _service.GetPriceAsync(id);
        if (price == null)
            return NotFound();

        return View(price);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            await _service.DeletePriceAsync(id);
            TempData["Success"] = "Room price deleted successfully.";
        }
        catch (Exception)
        {
            TempData["Error"] = "Could not delete this room price. It may be referenced by historical records.";
        }

        return RedirectToAction(nameof(Index));
    }

    private void ValidatePricingModel(RoomPriceFormViewModel model)
    {
        if (model.PricingType == "Nightly")
        {
            if (!model.NightlyRate.HasValue || model.NightlyRate.Value <= 0)
            {
                ModelState.AddModelError(nameof(model.NightlyRate), "Please specify a valid Nightly Rate greater than 0.");
            }
        }
        else // Hourly
        {
            if ((!model.HourlyRate.HasValue || model.HourlyRate.Value <= 0) && (!model.Slots.Any(s => s.Price > 0)))
            {
                ModelState.AddModelError(nameof(model.HourlyRate), "Please specify an Hourly Rate or at least one hourly time slot.");
            }
        }

        for (int i = 0; i < model.Slots.Count; i++)
        {
            var s = model.Slots[i];
            string slotLabel = string.IsNullOrWhiteSpace(s.SlotName) ? $"Slot #{i + 1}" : s.SlotName;

            if (s.StartTimeString == s.EndTimeString)
            {
                ModelState.AddModelError($"Slots[{i}].EndTimeString", $"{slotLabel}: Start time and end time cannot be identical.");
            }
            if (s.Price <= 0)
            {
                ModelState.AddModelError($"Slots[{i}].Price", $"{slotLabel}: Price must be greater than 0.");
            }
        }
    }

    private async Task PopulateRoomTypesAsync(RoomPriceFormViewModel model)
    {
        var types = await _service.GetRoomTypesAsync();
        model.RoomTypeList = types.Select(r => new SelectListItem
        {
            Value = r.RoomTypeId.ToString(),
            Text = r.RoomTypeName
        }).ToList();
    }
}
