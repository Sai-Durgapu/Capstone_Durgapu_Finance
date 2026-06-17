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
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FinanceBilling.Web.Controllers;

[Authorize]
public class PaymentController : Controller
{
    private readonly IConfiguration _configuration;
    private readonly FinanceDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public PaymentController(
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

        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new List<PaymentViewModel>();

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            var customer = customers.FirstOrDefault(c => c.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (customer == null)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
            
            // Fetch invoices for this customer
            var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
            var customerInvoiceIds = invoices.Where(i => i.CustomerId == customer.Id).Select(i => i.Id).ToHashSet();

            payments = payments.Where(p => customerInvoiceIds.Contains(p.InvoiceId)).ToList();
        }

        return View(payments);
    }

    [Authorize(Roles = "Admin,Manager,Accountant,Customer")]
    public async Task<IActionResult> Details(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payment = await client.GetFromJsonAsync<PaymentViewModel>($"{baseUrl}/api/Payment/{id}");
        if (payment == null)
        {
            return NotFound();
        }

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            var customer = customers.FirstOrDefault(c => c.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            
            var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{payment.InvoiceId}");
            if (customer == null || invoice == null || invoice.CustomerId != customer.Id)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
        }

        return View(payment);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
        ViewBag.Invoices = invoices.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) && !i.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)).ToList();

        var model = new PaymentViewModel
        {
            PaymentDate = DateTime.Today,
            TransactionReference = "TXN-" + DateTime.Now.ToString("yyyyMMddHHmmss")
        };

        return View(model);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaymentViewModel model)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        if (model.PaymentDate == DateTime.MinValue || model.PaymentDate.Year < 1900)
        {
            model.PaymentDate = DateTime.Today;
        }

        if (!ModelState.IsValid)
        {
            var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
            ViewBag.Invoices = invoices.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) && !i.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)).ToList();
            return View(model);
        }

        var dto = new
        {
            model.InvoiceId,
            model.AmountPaid,
            PaymentDate = model.PaymentDate.ToString("o"),
            model.TransactionReference,
            model.PaymentMethod
        };

        var response = await client.PostAsJsonAsync($"{baseUrl}/api/Payment", dto);
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var invoice = _dbContext.Invoices.Find(model.InvoiceId);
                var invoiceNum = invoice != null ? invoice.InvoiceNumber : $"Invoice #{model.InvoiceId}";
                var notification = new Notification
                {
                    Message = $"Payment of ₹{model.AmountPaid:N2} recorded for Invoice {invoiceNum}. Ref: {model.TransactionReference}",
                    Type = "success",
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

        ModelState.AddModelError(string.Empty, "Failed to create payment in API.");
        var invoicesList = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
        ViewBag.Invoices = invoicesList.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) && !i.Status.Equals("Paid", StringComparison.OrdinalIgnoreCase)).ToList();
        return View(model);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payment = await client.GetFromJsonAsync<PaymentViewModel>($"{baseUrl}/api/Payment/{id}");
        if (payment == null)
        {
            return NotFound();
        }

        if (payment.PaymentDate == DateTime.MinValue || payment.PaymentDate.Year < 1900)
        {
            payment.PaymentDate = DateTime.Today;
        }

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
        ViewBag.Invoices = invoices.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();

        return View(payment);
    }

    [Authorize(Roles = "Admin,Accountant")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PaymentViewModel model)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        if (model.PaymentDate == DateTime.MinValue || model.PaymentDate.Year < 1900)
        {
            model.PaymentDate = DateTime.Today;
        }

        if (!ModelState.IsValid)
        {
            var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
            ViewBag.Invoices = invoices.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
            return View(model);
        }

        var dto = new
        {
            model.InvoiceId,
            model.AmountPaid,
            PaymentDate = model.PaymentDate.ToString("o"),
            model.TransactionReference,
            model.PaymentMethod
        };

        var response = await client.PutAsJsonAsync($"{baseUrl}/api/Payment/{id}", dto);
        if (response.IsSuccessStatusCode)
        {
            try
            {
                var invoice = _dbContext.Invoices.Find(model.InvoiceId);
                var invoiceNum = invoice != null ? invoice.InvoiceNumber : $"Invoice #{model.InvoiceId}";
                var notification = new Notification
                {
                    Message = $"Payment Ref {model.TransactionReference} updated for Invoice {invoiceNum}. Amount: ₹{model.AmountPaid:N2}",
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

        ModelState.AddModelError(string.Empty, "Failed to update payment.");
        var invoicesList = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new List<InvoiceViewModel>();
        ViewBag.Invoices = invoicesList.Where(i => !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payment = await client.GetFromJsonAsync<PaymentViewModel>($"{baseUrl}/api/Payment/{id}");
        if (payment == null)
        {
            return NotFound();
        }

        return View(payment);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var response = await client.DeleteAsync($"{baseUrl}/api/Payment/{id}");
        if (response.IsSuccessStatusCode)
        {
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, "Failed to delete payment.");
        var payment = await client.GetFromJsonAsync<PaymentViewModel>($"{baseUrl}/api/Payment/{id}");
        return View(payment);
    }

    [HttpGet]
    public async Task<IActionResult> ExportReceiptPdf(int id)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payment = await client.GetFromJsonAsync<PaymentViewModel>($"{baseUrl}/api/Payment/{id}");
        if (payment == null)
        {
            return NotFound("Payment record not found.");
        }

        if (User.IsInRole("Customer"))
        {
            var userEmail = User.Identity?.Name;
            var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new List<CustomerViewModel>();
            var customer = customers.FirstOrDefault(c => c.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            
            var invoice = await client.GetFromJsonAsync<InvoiceViewModel>($"{baseUrl}/api/Invoice/{payment.InvoiceId}");
            if (customer == null || invoice == null || invoice.CustomerId != customer.Id)
            {
                return RedirectToAction("AccessDenied", "Account");
            }
        }

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(1.5f, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("DurgapuFinance").SemiBold().FontSize(18).FontColor(Colors.Blue.Medium);
                        col.Item().Text("Payment Receipt").FontSize(12).FontColor(Colors.Grey.Darken2).Bold();
                    });
                    row.ConstantItem(100).Column(col =>
                    {
                        col.Item().AlignRight().Text($"Date: {payment.PaymentDate:yyyy-MM-dd}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                {
                    col.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(5).Text(x => {
                        x.Span("Receipt Reference: ").Bold();
                        x.Span(payment.TransactionReference).FontColor(Colors.Blue.Medium).Bold();
                    });

                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(120);
                            columns.RelativeColumn();
                        });

                        table.Cell().PaddingBottom(5).Text("Billed Client:").Bold();
                        table.Cell().PaddingBottom(5).Text(payment.CustomerName);

                        table.Cell().PaddingBottom(5).Text("Associated Invoice:").Bold();
                        table.Cell().PaddingBottom(5).Text(payment.InvoiceNumber);

                        table.Cell().PaddingBottom(5).Text("Payment Method:").Bold();
                        table.Cell().PaddingBottom(5).Text(payment.PaymentMethod);

                        table.Cell().PaddingBottom(5).Text("Date Received:").Bold();
                        table.Cell().PaddingBottom(5).Text(payment.PaymentDate.ToString("MMMM dd, yyyy"));
                    });

                    col.Item().PaddingTop(20).Background(Colors.Green.Lighten5).Border(1).BorderColor(Colors.Green.Lighten3).Padding(15).AlignCenter().Column(innerCol =>
                    {
                        innerCol.Item().AlignCenter().Text("TOTAL AMOUNT PAID").FontSize(9).FontColor(Colors.Green.Darken2).Bold();
                        innerCol.Item().AlignCenter().Text($"₹ {payment.AmountPaid:N2}").FontSize(24).FontColor(Colors.Green.Darken3).Bold();
                    });

                    col.Item().PaddingTop(20).AlignCenter().Text("Thank you for your payment!").Italic().FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("DurgapuFinance Billing Platform").FontSize(8).FontColor(Colors.Grey.Lighten1);
                });
            });
        }).GeneratePdf();

        return File(pdfBytes, "application/pdf", $"receipt_{payment.TransactionReference}.pdf");
    }
}