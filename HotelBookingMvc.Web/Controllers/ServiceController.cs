using Hotelbooking.Database.Context;
using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;


namespace HotelBookingMvc.Web.Controllers;
public class ServiceController : Controller
{
    private readonly Service_Service _service;
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<ServiceController> _logger;

    private readonly string[] _allowedExtensions =
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    // Maximum allowed file size: 5 MB
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    public ServiceController(
        Service_Service service,
        AppDbContext db,
        IWebHostEnvironment environment,
        ILogger<ServiceController> logger)
    {
        _service = service;
        _db = db;
        _environment = environment;
        _logger = logger;
    }

    // ─── Helper: make sure at least one category exists and populate ViewBag ─────

    private async Task EnsureCategoriesAsync()
    {
        var categories = await _db.TblServiceCategories
            .Where(c => c.Status)
            .OrderBy(c => c.CategoryName)
            .ToListAsync();

        if (!categories.Any())
        {
            _logger.LogInformation(
                "No service categories found. Creating default 'Food & Beverage' category.");

            var defaultCategory = new TblServiceCategory
            {
                CategoryName = "Food & Beverage",
                Description  = "Restaurant and in-room dining services",
                Status       = true
            };
            _db.TblServiceCategories.Add(defaultCategory);
            await _db.SaveChangesAsync();
            categories = await _db.TblServiceCategories
                .Where(c => c.Status)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();
        }

        ViewBag.Categories = categories;
    }

    // ─── INDEX ────────────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        var services = await _service.GetServicesAsync();
        ViewBag.ServiceImages = GetServiceImages();
        await EnsureCategoriesAsync();
        return View(services);
    }

    // ─── CREATE (GET) ─────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await EnsureCategoriesAsync();
        return View();
    }

    // ─── CREATE (POST) ────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        TblService service,
        IFormFile? Photo)
    {
        // ── 1. Ensure a valid category is selected ───────────────────────────────
        //    The form sends the selected ServiceCategoryId.
        //    If it is still 0 (e.g. user bypassed the dropdown), auto-assign.
        if (service.ServiceCategoryId <= 0)
        {
            var firstCat = await _db.TblServiceCategories
                .Where(c => c.Status)
                .FirstOrDefaultAsync();

            if (firstCat != null)
            {
                service.ServiceCategoryId = firstCat.ServiceCategoryId;
                // Clear any model-state error for this field so validation passes
                ModelState.Remove(nameof(service.ServiceCategoryId));
            }
            else
            {
                ModelState.AddModelError(
                    nameof(service.ServiceCategoryId),
                    "No service category is available. Please create one first.");
            }
        }

        // ── 2. Validate image before checking ModelState ──────────────────────────
        if (Photo != null && Photo.Length > 0)
        {
            if (!IsValidImage(Photo))
            {
                ModelState.AddModelError(
                    "Photo",
                    "Only JPG, JPEG, PNG and WEBP images are allowed (max 5 MB).");
            }
            else if (Photo.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError("Photo", "Image must be smaller than 5 MB.");
            }
        }

        // ── 3. Return form if invalid ─────────────────────────────────────────────
        if (!ModelState.IsValid)
        {
            await EnsureCategoriesAsync();
            return View(service);
        }

        // ── 4. Save to database ───────────────────────────────────────────────────
        var (success, errorMessage) = await _service.CreateServiceAsync(service);

        if (!success)
        {
            _logger.LogWarning(
                "CreateServiceAsync returned false. Reason: {Reason}", errorMessage);

            // Show a developer-friendly message in development; generic in production
            string userMsg = "Unable to save the service. Please check the values and try again.";

            // Uncomment the next line to show the DB error in development:
            // userMsg = errorMessage ?? userMsg;

            TempData["Error"] = userMsg;
            await EnsureCategoriesAsync();
            return View(service);
        }

        // ── 5. Save image AFTER we have the new ServiceId ─────────────────────────
        if (Photo != null && Photo.Length > 0)
        {
            await SaveServiceImageAsync(service.ServiceId, Photo);
        }

        TempData["Success"] = "Service created successfully!";
        return RedirectToAction(nameof(Index));
    }

    // ─── EDIT (GET) ───────────────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _service.GetServiceByIdAsync(id);
        if (service == null)
            return NotFound();

        ViewBag.CurrentImage = GetServiceImage(id);
        await EnsureCategoriesAsync();
        return View(service);
    }

    // ─── EDIT (POST) ──────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        TblService service,
        IFormFile? Photo)
    {
        // ── 1. Validate image ────────────────────────────────────────────────────
        if (Photo != null && Photo.Length > 0)
        {
            if (!IsValidImage(Photo))
            {
                ModelState.AddModelError(
                    "Photo",
                    "Only JPG, JPEG, PNG and WEBP images are allowed (max 5 MB).");
            }
            else if (Photo.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError("Photo", "Image must be smaller than 5 MB.");
            }
        }

        // ── 2. Return form if invalid ────────────────────────────────────────────
        if (!ModelState.IsValid)
        {
            ViewBag.CurrentImage = GetServiceImage(service.ServiceId);
            await EnsureCategoriesAsync();
            return View(service);
        }

        // ── 3. Save updated fields to database ───────────────────────────────────
        var (success, errorMessage) = await _service.UpdateServiceAsync(service);

        if (!success)
        {
            _logger.LogWarning(
                "UpdateServiceAsync returned false for ServiceId={Id}. Reason: {Reason}",
                service.ServiceId, errorMessage);

            TempData["Error"] = errorMessage ?? "Unable to update the service. Please try again.";
            ViewBag.CurrentImage = GetServiceImage(service.ServiceId);
            await EnsureCategoriesAsync();
            return View(service);
        }

        // ── 4. Replace image only when a new one was uploaded ─────────────────────
        if (Photo != null && Photo.Length > 0)
        {
            DeleteServiceImages(service.ServiceId);
            await SaveServiceImageAsync(service.ServiceId, Photo);
        }

        TempData["Success"] = "Service updated successfully!";
        return RedirectToAction(nameof(Index));
    }

    // ─── DELETE (POST) ────────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, errorMessage) = await _service.DeleteServiceAsync(id);

        if (success)
        {
            DeleteServiceImages(id);
            TempData["Success"] = "Service deleted successfully!";
        }
        else
        {
            TempData["Error"] = errorMessage ?? "Unable to delete the service.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ─── IMAGE HELPERS ────────────────────────────────────────────────────────────

    private bool IsValidImage(IFormFile photo)
    {
        string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        return _allowedExtensions.Contains(extension);
    }

    private async Task SaveServiceImageAsync(int serviceId, IFormFile photo)
    {
        try
        {
            string folder = Path.Combine(_environment.WebRootPath, "images", "services");

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            string fileName = $"{serviceId}{extension}";
            string filePath = Path.Combine(folder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await photo.CopyToAsync(stream);

            _logger.LogInformation(
                "Image saved for ServiceId={ServiceId} at {FilePath}", serviceId, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to save image for ServiceId={ServiceId}", serviceId);
        }
    }

    private void DeleteServiceImages(int serviceId)
    {
        string folder = Path.Combine(_environment.WebRootPath, "images", "services");

        if (!Directory.Exists(folder))
            return;

        foreach (string extension in _allowedExtensions)
        {
            string filePath = Path.Combine(folder, $"{serviceId}{extension}");
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
                _logger.LogInformation(
                    "Deleted old image: {FilePath}", filePath);
            }
        }
    }

    private string? GetServiceImage(int serviceId)
    {
        string folder = Path.Combine(_environment.WebRootPath, "images", "services");

        if (!Directory.Exists(folder))
            return null;

        foreach (string extension in _allowedExtensions)
        {
            string filePath = Path.Combine(folder, $"{serviceId}{extension}");
            if (System.IO.File.Exists(filePath))
                return $"/images/services/{serviceId}{extension}";
        }

        return null;
    }

    private Dictionary<int, string> GetServiceImages()
    {
        var result = new Dictionary<int, string>();
        string folder = Path.Combine(_environment.WebRootPath, "images", "services");

        if (!Directory.Exists(folder))
            return result;

        foreach (string extension in _allowedExtensions)
        {
            string[] files = Directory.GetFiles(folder, $"*{extension}");
            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                if (int.TryParse(fileName, out int serviceId))
                    result[serviceId] = $"/images/services/{fileName}{extension}";
            }
        }

        return result;
    }
}