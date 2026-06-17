using FinanceBilling.Web.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Domain.Entities;
using Microsoft.AspNetCore.SignalR;
using FinanceBilling.Web.Hubs;

namespace FinanceBilling.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Accountant")]
public class DashboardController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly FinanceDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public DashboardController(
        IConfiguration configuration,
        FinanceDbContext dbContext,
        IHubContext<NotificationHub> hubContext)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    public async Task<IActionResult> Index()
    {
        // Check for overdue invoices and trigger notifications
        try
        {
            var today = DateTime.Today;
            var overdueInvoices = _dbContext.Invoices
                .Where(i => i.DueDate < today && i.Status != FinanceBilling.Domain.Enums.InvoiceStatus.Paid && i.Status != FinanceBilling.Domain.Enums.InvoiceStatus.Cancelled)
                .ToList();

            foreach (var inv in overdueInvoices)
            {
                string msg = $"Invoice {inv.InvoiceNumber} is overdue!";
                if (!_dbContext.Notifications.Any(n => n.Message == msg))
                {
                    var notification = new Notification
                    {
                        Message = msg,
                        Type = "danger",
                        CreatedDate = DateTime.UtcNow
                    };
                    _dbContext.Notifications.Add(notification);
                    await _dbContext.SaveChangesAsync();

                    await _hubContext.Clients.All.SendAsync("ReceiveNotification", msg, "danger");
                }
            }
        }
        catch (Exception)
        {
            // Fail-safe
        }

        try
        {
            var baseUrl = _configuration["ApiSettings:BaseUrl"];
            using var client = new HttpClient();

            var dashboard = await client.GetFromJsonAsync<DashboardViewModel>($"{baseUrl}/api/Dashboard");

            return View(dashboard ?? new DashboardViewModel());
        }
        catch (Exception ex)
        {
            // Fail gracefully
            ViewBag.ErrorMessage = ex.Message;
            return View(new DashboardViewModel());
        }
    }
}