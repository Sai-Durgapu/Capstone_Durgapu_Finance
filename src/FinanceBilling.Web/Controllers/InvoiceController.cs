using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FinanceBilling.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using FinanceBilling.Web.Hubs;

namespace FinanceBilling.Web.Controllers;

[Authorize]
public class InvoiceController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly FinanceDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public InvoiceController(
        IConfiguration configuration,
        FinanceDbContext dbContext,
        IHubContext<NotificationHub> hubContext)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    [Authorize(Roles = "Admin,Manager,Accountant,Customer")]
    public async Task<IActionResult> Index()
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            var customer = customers.FirstOrDefault(c => c.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (customer == null)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            invoices = invoices.Where(i => i.CustomerId == customer.Id).ToList();
        }

        return View(invoices);
    }

    [Authorize(Roles = "Admin,Manager,Accountant,Customer")]
    public async Task<IActionResult> Details(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{id}");
        if (invoice == null)
        {
            return NotFound();
        }

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            var customer = customers.FirstOrDefault(c => c.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (customer == null || invoice.CustomerId != customer.Id)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
        }

        // Fetch payments for this invoice
        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new List<PaymentViewModel>();
        ViewBag.Payments = payments.Where(p => p.InvoiceId == id).ToList();

        return View(invoice);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
        ViewBag.Customers = customers;

        var model = new InvoiceViewModel
        {
            InvoiceDate = DateTime.Today,
            DueDate = DateTime.Today.AddDays(30),
            InvoiceNumber = "INV-" + DateTime.Now.ToString("yyyyMMddHHmmss")
        };

        return View(model);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InvoiceViewModel model)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        if (model.InvoiceDate == DateTime.MinValue || model.InvoiceDate.Year < 1900)
        {
            model.InvoiceDate = DateTime.Today;
        }
        if (model.DueDate == DateTime.MinValue || model.DueDate.Year < 1900)
        {
            model.DueDate = model.InvoiceDate.AddDays(30);
        }
        if (model.DueDate < model.InvoiceDate)
        {
            ModelState.AddModelError("DueDate", "Due Date cannot be before the Invoice Date.");
        }

        if (!ModelState.IsValid)
        {
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            ViewBag.Customers = customers;
            return View(model);
        }

        var dto = new
        {
            model.InvoiceNumber,
            model.Amount,
            InvoiceDate = model.InvoiceDate.ToString("o"),
            DueDate = model.DueDate.ToString("o"),
            model.CustomerId,
            model.Status
        };

        var response = await client.PostAsJsonAsync($"{baseUrl}/api/Invoice", dto);
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var customer = _dbContext.Customers.Find(model.CustomerId);
                var customerName = customer != null ? customer.Name : $"Customer #{model.CustomerId}";
                var notification = new Notification
                {
                    Message = $"New Invoice {model.InvoiceNumber} created for {customerName} of amount ₹{model.Amount:N2}",
                    Type = "info",
                    CreatedDate = DateTime.UtcNow
                };
                _dbContext.Notifications.Add(notification);
                await _dbContext.SaveChangesAsync();

                await _hubContext.Clients.All.SendAsync("ReceiveNotification", notification.Message, notification.Type);
            }
            catch (Exception)
            {
                // Fail-safe
            }
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, "Failed to create invoice from API.");
        var customersList = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
        ViewBag.Customers = customersList;
        return View(model);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{id}");
        if (invoice == null)
        {
            return NotFound();
        }

        if (invoice.InvoiceDate == DateTime.MinValue || invoice.InvoiceDate.Year < 1900)
        {
            invoice.InvoiceDate = DateTime.Today;
        }
        if (invoice.DueDate == DateTime.MinValue || invoice.DueDate.Year < 1900)
        {
            invoice.DueDate = invoice.InvoiceDate.AddDays(30);
        }

        var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
        ViewBag.Customers = customers;

        return View(invoice);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InvoiceViewModel model)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        if (model.InvoiceDate == DateTime.MinValue || model.InvoiceDate.Year < 1900)
        {
            model.InvoiceDate = DateTime.Today;
        }
        if (model.DueDate == DateTime.MinValue || model.DueDate.Year < 1900)
        {
            model.DueDate = model.InvoiceDate.AddDays(30);
        }
        if (model.DueDate < model.InvoiceDate)
        {
            ModelState.AddModelError("DueDate", "Due Date cannot be before the Invoice Date.");
        }

        if (!ModelState.IsValid)
        {
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            ViewBag.Customers = customers;
            return View(model);
        }

        var dto = new
        {
            model.InvoiceNumber,
            model.Amount,
            InvoiceDate = model.InvoiceDate.ToString("o"),
            DueDate = model.DueDate.ToString("o"),
            model.CustomerId,
            model.Status
        };

        var response = await client.PutAsJsonAsync($"{baseUrl}/api/Invoice/{id}", dto);
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var customer = _dbContext.Customers.Find(model.CustomerId);
                var customerName = customer != null ? customer.Name : $"Customer #{model.CustomerId}";
                var notification = new Notification
                {
                    Message = $"Invoice {model.InvoiceNumber} updated for {customerName}. New Amount: ₹{model.Amount:N2}",
                    Type = "info",
                    CreatedDate = DateTime.UtcNow
                };
                _dbContext.Notifications.Add(notification);
                await _dbContext.SaveChangesAsync();

                await _hubContext.Clients.All.SendAsync("ReceiveNotification", notification.Message, notification.Type);
            }
            catch (Exception)
            {
                // Fail-safe
            }
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, "Failed to update invoice.");
        var customersList = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
        ViewBag.Customers = customersList;
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{id}");
        if (invoice == null)
        {
            return NotFound();
        }

        return View(invoice);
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

        ModelState.AddModelError(string.Empty, "Failed to delete invoice.");
        var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{id}");
        return View(invoice);
    }
}