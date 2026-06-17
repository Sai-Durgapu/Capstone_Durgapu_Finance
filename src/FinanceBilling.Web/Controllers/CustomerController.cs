using FinanceBilling.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using FinanceBilling.Web.Hubs;
using System;

namespace FinanceBilling.Web.Controllers;

[Authorize]
public class CustomerController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly FinanceDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public CustomerController(
        IConfiguration configuration,
        FinanceDbContext dbContext,
        IHubContext<NotificationHub> hubContext)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    [Authorize(Roles = "Admin,Manager,Accountant")]
    public async Task<IActionResult> Index(
        string? search = null,
        string? sortBy = null,
        string? sortOrder = null,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var url = $"{baseUrl}/api/Customer/filtered?search={search}&sortBy={sortBy}&sortOrder={sortOrder}&pageNumber={pageNumber}&pageSize={pageSize}";
        var pagedResult = await client.GetFromJsonAsync<CustomerIndexViewModel>(url);

        var model = pagedResult ?? new CustomerIndexViewModel();
        model.Search = search;
        model.SortBy = sortBy;
        model.SortOrder = sortOrder;
        model.PageNumber = pageNumber;
        model.PageSize = pageSize;

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customer = await client.GetFromJsonAsync<CustomerViewModel>($"{baseUrl}/api/Customer/{id}");
        if (customer == null)
        {
            return NotFound();
        }

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            if (string.IsNullOrEmpty(userEmail) || !userEmail.Equals(customer.Email, StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("AccessDenied", "Account");
            }
        }

        // Fetch Invoices to show history
        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice");
        ViewBag.Invoices = invoices?.FindAll(i => i.CustomerId == id) ?? new List<InvoiceViewModel>();

        return View(customer);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View(new CustomerViewModel());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var response = await client.PostAsJsonAsync($"{baseUrl}/api/Customer", model);
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var notification = new Notification
                {
                    Message = $"New customer created: {model.Name} ({model.Email})",
                    Type = "success",
                    CreatedDate = DateTime.UtcNow
                };
                _dbContext.Notifications.Add(notification);
                await _dbContext.SaveChangesAsync();

                await _hubContext.Clients.All.SendAsync("ReceiveNotification", notification.Message, notification.Type);
            }
            catch (Exception)
            {
                // Fail-safe for notification database / hub errors
            }

            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", "Failed to create customer. Please check your inputs.");
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customer = await client.GetFromJsonAsync<CustomerViewModel>($"{baseUrl}/api/Customer/{id}");
        if (customer == null)
        {
            return NotFound();
        }

        return View(customer);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CustomerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var response = await client.PutAsJsonAsync($"{baseUrl}/api/Customer/{id}", model);
        if (response.IsSuccessStatusCode)
        {
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", "Failed to update customer.");
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customer = await client.GetFromJsonAsync<CustomerViewModel>($"{baseUrl}/api/Customer/{id}");
        if (customer == null)
        {
            return NotFound();
        }

        return View(customer);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var response = await client.DeleteAsync($"{baseUrl}/api/Customer/{id}");
        if (response.IsSuccessStatusCode)
        {
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(Delete), new { id });
    }
}