using Hotelbooking.Database.Models;
using HotelBookingMvc.Web.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace HotelBookingMvc.Web.Controllers;
public class CustomerController : Controller
{
    private readonly Customer_Service _customerService;

    public CustomerController(Customer_Service customerService)
    {
        _customerService = customerService;
    }

    // GET: /Customer
    public async Task<IActionResult> Index()
    {
        var customers = await _customerService.GetCustomersAsync();
        return View(customers);
    }

    // GET: /Customer/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Customer/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TblCustomer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            customer.Name = "Walk-in Customer";
        }

        if (string.IsNullOrWhiteSpace(customer.Phone))
        {
            customer.Phone = null;
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            customer.Email = null;
        }

        ModelState.Remove(nameof(customer.Name));
        ModelState.Remove(nameof(customer.Phone));
        ModelState.Remove(nameof(customer.Email));
        ModelState.Remove(nameof(customer.TblBookings));

        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        var (success, errorMessage) = await _customerService.CreateCustomerAsync(customer);

        if (!success)
        {
            TempData["Error"] = errorMessage ?? "Unable to create customer.";
            return View(customer);
        }

        TempData["Success"] = "Customer Created Successfully!";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Customer/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _customerService.GetCustomerByIdAsync(id);

        if (customer == null)
        {
            TempData["Error"] = "Customer not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(customer);
    }

    // POST: /Customer/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(TblCustomer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            customer.Name = "Walk-in Customer";
        }

        if (string.IsNullOrWhiteSpace(customer.Phone))
        {
            customer.Phone = null;
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            customer.Email = null;
        }

        ModelState.Remove(nameof(customer.Name));
        ModelState.Remove(nameof(customer.Phone));
        ModelState.Remove(nameof(customer.Email));
        ModelState.Remove(nameof(customer.TblBookings));

        if (!ModelState.IsValid)
        {
            return View(customer);
        }

        var (success, errorMessage) = await _customerService.UpdateCustomerAsync(customer);

        if (!success)
        {
            TempData["Error"] = errorMessage ?? "Unable to update customer.";
            return View(customer);
        }

        TempData["Success"] = "Customer Updated Successfully!";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Customer/ToggleStatus/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var (success, message, _) = await _customerService.ToggleCustomerStatusAsync(id);

        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message ?? "Failed to update customer status.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: /Customer/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, message) = await _customerService.DeleteCustomerAsync(id);

        if (!success)
        {
            TempData["Error"] = message;
        }
        else
        {
            TempData["Success"] = message;
        }

        return RedirectToAction(nameof(Index));
    }
}
