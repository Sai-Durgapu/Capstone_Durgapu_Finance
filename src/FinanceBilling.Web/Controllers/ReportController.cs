using FinanceBilling.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FinanceBilling.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Accountant")]
public class ReportController : Controller
{
    private readonly IConfiguration _configuration;

    public ReportController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        return RedirectToAction(nameof(Customer));
    }

    public async Task<IActionResult> Customer(string? search = null, string? export = null)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new();
        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();
        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var reportData = customers
            .Where(c => string.IsNullOrWhiteSpace(search) || 
                        c.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || 
                        c.CustomerCode.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(c =>
            {
                var custInvoices = invoices.Where(i => i.CustomerId == c.Id && !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
                var totalAmount = custInvoices.Sum(i => i.Amount);
                var totalPaid = payments.Where(p => custInvoices.Any(i => i.Id == p.InvoiceId)).Sum(p => p.AmountPaid);

                return new CustomerReportItemViewModel
                {
                    CustomerCode = c.CustomerCode,
                    Name = c.Name,
                    Email = c.Email,
                    Phone = c.Phone,
                    TotalInvoices = custInvoices.Count,
                    TotalAmount = totalAmount,
                    TotalPaid = totalPaid,
                    OutstandingAmount = totalAmount - totalPaid
                };
            }).ToList();

        if (export == "csv")
        {
            var csv = new StringBuilder();
            csv.AppendLine("Customer Code,Name,Email,Phone,Total Invoices,Total Amount,Total Paid,Outstanding Amount");
            foreach (var item in reportData)
            {
                csv.AppendLine($"\"{item.CustomerCode}\",\"{item.Name}\",\"{item.Email}\",\"{item.Phone}\",{item.TotalInvoices},{item.TotalAmount},{item.TotalPaid},{item.OutstandingAmount}");
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"customer_report_{DateTime.Now:yyyyMMdd}.csv");
        }

        ViewBag.Search = search;
        return View(reportData);
    }

    public async Task<IActionResult> Invoice(string? status = null, DateTime? startDate = null, DateTime? endDate = null, string? export = null)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();

        var reportData = invoices
            .Where(i => (string.IsNullOrWhiteSpace(status) || i.Status.Equals(status, StringComparison.OrdinalIgnoreCase)) &&
                        (!startDate.HasValue || i.InvoiceDate >= startDate.Value) &&
                        (!endDate.HasValue || i.InvoiceDate <= endDate.Value))
            .Select(i => new InvoiceReportItemViewModel
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                CustomerName = i.CustomerName,
                InvoiceDate = i.InvoiceDate,
                DueDate = i.DueDate,
                Amount = i.Amount,
                Status = i.Status
            })
            .OrderByDescending(i => i.InvoiceDate)
            .ToList();

        if (export == "csv")
        {
            var csv = new StringBuilder();
            csv.AppendLine("Invoice Number,Customer Name,Invoice Date,Due Date,Amount,Status");
            foreach (var item in reportData)
            {
                csv.AppendLine($"\"{item.InvoiceNumber}\",\"{item.CustomerName}\",\"{item.InvoiceDate:yyyy-MM-dd}\",\"{item.DueDate:yyyy-MM-dd}\",{item.Amount},\"{item.Status}\"");
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"invoice_report_{DateTime.Now:yyyyMMdd}.csv");
        }

        ViewBag.Status = status;
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        return View(reportData);
    }

    public async Task<IActionResult> Payment(string? paymentMethod = null, DateTime? startDate = null, DateTime? endDate = null, string? export = null)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var reportData = payments
            .Where(p => (string.IsNullOrWhiteSpace(paymentMethod) || p.PaymentMethod.Contains(paymentMethod, StringComparison.OrdinalIgnoreCase)) &&
                        (!startDate.HasValue || p.PaymentDate >= startDate.Value) &&
                        (!endDate.HasValue || p.PaymentDate <= endDate.Value))
            .Select(p => new PaymentReportItemViewModel
            {
                Id = p.Id,
                TransactionReference = p.TransactionReference,
                InvoiceNumber = p.InvoiceNumber,
                CustomerName = p.CustomerName,
                PaymentDate = p.PaymentDate,
                AmountPaid = p.AmountPaid,
                PaymentMethod = p.PaymentMethod
            })
            .OrderByDescending(p => p.PaymentDate)
            .ToList();

        if (export == "csv")
        {
            var csv = new StringBuilder();
            csv.AppendLine("Transaction Reference,Invoice Number,Customer Name,Payment Date,Amount Paid,Payment Method");
            foreach (var item in reportData)
            {
                csv.AppendLine($"\"{item.TransactionReference}\",\"{item.InvoiceNumber}\",\"{item.CustomerName}\",\"{item.PaymentDate:yyyy-MM-dd}\",{item.AmountPaid},\"{item.PaymentMethod}\"");
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"payment_report_{DateTime.Now:yyyyMMdd}.csv");
        }

        ViewBag.PaymentMethod = paymentMethod;
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        return View(reportData);
    }

    public async Task<IActionResult> Revenue(DateTime? startDate = null, DateTime? endDate = null, string? export = null)
    {
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();
        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var filteredInvoices = invoices
            .Where(i => (!startDate.HasValue || i.InvoiceDate >= startDate.Value) &&
                        (!endDate.HasValue || i.InvoiceDate <= endDate.Value) &&
                        !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var filteredPayments = payments
            .Where(p => (!startDate.HasValue || p.PaymentDate >= startDate.Value) &&
                        (!endDate.HasValue || p.PaymentDate <= endDate.Value))
            .ToList();

        // Group by Period (Year-Month)
        var months = filteredInvoices.Select(i => i.InvoiceDate.ToString("yyyy-MM"))
            .Union(filteredPayments.Select(p => p.PaymentDate.ToString("yyyy-MM")))
            .Distinct()
            .OrderByDescending(m => m)
            .ToList();

        var reportData = months.Select(m =>
        {
            var monthlyInvoices = filteredInvoices.Where(i => i.InvoiceDate.ToString("yyyy-MM") == m).ToList();
            var monthlyPayments = filteredPayments.Where(p => p.PaymentDate.ToString("yyyy-MM") == m).ToList();

            var invoiced = monthlyInvoices.Sum(i => i.Amount);
            var collected = monthlyPayments.Sum(p => p.AmountPaid);

            return new RevenueReportItemViewModel
            {
                Period = m,
                InvoicedAmount = invoiced,
                CollectedAmount = collected,
                PendingAmount = invoiced - collected,
                InvoicesCount = monthlyInvoices.Count,
                PaymentsCount = monthlyPayments.Count
            };
        }).ToList();

        if (export == "csv")
        {
            var csv = new StringBuilder();
            csv.AppendLine("Period,Invoiced Amount,Collected Amount,Pending Amount,Invoices Count,Payments Count");
            foreach (var item in reportData)
            {
                csv.AppendLine($"\"{item.Period}\",{item.InvoicedAmount},{item.CollectedAmount},{item.PendingAmount},{item.InvoicesCount},{item.PaymentsCount}");
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"revenue_report_{DateTime.Now:yyyyMMdd}.csv");
        }

        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        return View(reportData);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCustomerPdf(string? search = null)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var customers = await client.GetFromJsonAsync<List<CustomerViewModel>>($"{baseUrl}/api/Customer") ?? new();
        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();
        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var reportData = customers
            .Where(c => string.IsNullOrWhiteSpace(search) || 
                        c.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || 
                        c.CustomerCode.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(c =>
            {
                var custInvoices = invoices.Where(i => i.CustomerId == c.Id && !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
                var totalAmount = custInvoices.Sum(i => i.Amount);
                var totalPaid = payments.Where(p => custInvoices.Any(i => i.Id == p.InvoiceId)).Sum(p => p.AmountPaid);

                return new CustomerReportItemViewModel
                {
                    CustomerCode = c.CustomerCode,
                    Name = c.Name,
                    Email = c.Email,
                    Phone = c.Phone,
                    TotalInvoices = custInvoices.Count,
                    TotalAmount = totalAmount,
                    TotalPaid = totalPaid,
                    OutstandingAmount = totalAmount - totalPaid
                };
            }).ToList();

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("DurgapuFinance").SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);
                        col.Item().Text("Customer Balance Summary Report").FontSize(11).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(150).Column(col =>
                    {
                        col.Item().AlignRight().Text($"Date: {DateTime.Now:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.5f); // Code
                            columns.RelativeColumn(3f);   // Name
                            columns.RelativeColumn(3f);   // Email
                            columns.RelativeColumn(2f);   // Phone
                            columns.RelativeColumn(1f);   // Invoices
                            columns.RelativeColumn(2f);   // Total Amt
                            columns.RelativeColumn(2f);   // Total Paid
                            columns.RelativeColumn(2f);   // Outstanding
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Code").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Name").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Email").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Phone").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Invs").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Total Amount").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Total Paid").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Outstanding").Bold();
                        });

                        foreach (var item in reportData)
                        {
                            table.Cell().Padding(5).Text(item.CustomerCode);
                            table.Cell().Padding(5).Text(item.Name);
                            table.Cell().Padding(5).Text(item.Email);
                            table.Cell().Padding(5).Text(item.Phone);
                            table.Cell().Padding(5).AlignRight().Text(item.TotalInvoices.ToString());
                            table.Cell().Padding(5).AlignRight().Text(item.TotalAmount.ToString("C2"));
                            table.Cell().Padding(5).AlignRight().Text(item.TotalPaid.ToString("C2"));
                            table.Cell().Padding(5).AlignRight().Text(item.OutstandingAmount.ToString("C2"));
                        }

                        // Totals Row
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("Grand Totals:").Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.TotalInvoices).ToString()).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.TotalAmount).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.TotalPaid).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.OutstandingAmount).ToString("C2")).Bold();
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(pdfBytes, "application/pdf", $"customer_report_{DateTime.Now:yyyyMMdd}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportInvoicePdf(string? status = null, DateTime? startDate = null, DateTime? endDate = null)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();

        var reportData = invoices
            .Where(i => (string.IsNullOrWhiteSpace(status) || i.Status.Equals(status, StringComparison.OrdinalIgnoreCase)) &&
                        (!startDate.HasValue || i.InvoiceDate >= startDate.Value) &&
                        (!endDate.HasValue || i.InvoiceDate <= endDate.Value))
            .Select(i => new InvoiceReportItemViewModel
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                CustomerName = i.CustomerName,
                InvoiceDate = i.InvoiceDate,
                DueDate = i.DueDate,
                Amount = i.Amount,
                Status = i.Status
            })
            .OrderByDescending(i => i.InvoiceDate)
            .ToList();

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("DurgapuFinance").SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);
                        col.Item().Text("Invoice Status Summary Report").FontSize(11).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(150).Column(col =>
                    {
                        col.Item().AlignRight().Text($"Date: {DateTime.Now:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2f);   // Invoice Number
                            columns.RelativeColumn(3f);   // Customer
                            columns.RelativeColumn(2f);   // Invoice Date
                            columns.RelativeColumn(2f);   // Due Date
                            columns.RelativeColumn(2f);   // Amount
                            columns.RelativeColumn(2f);   // Status
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Invoice #").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Customer").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Date Issued").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Due Date").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Amount").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Status").Bold();
                        });

                        foreach (var item in reportData)
                        {
                            table.Cell().Padding(5).Text(item.InvoiceNumber);
                            table.Cell().Padding(5).Text(item.CustomerName);
                            table.Cell().Padding(5).Text(item.InvoiceDate.ToString("yyyy-MM-dd"));
                            table.Cell().Padding(5).Text(item.DueDate.ToString("yyyy-MM-dd"));
                            table.Cell().Padding(5).AlignRight().Text(item.Amount.ToString("C2"));
                            table.Cell().Padding(5).Text(item.Status);
                        }

                        // Totals Row
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("Grand Totals:").Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.Amount).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(pdfBytes, "application/pdf", $"invoice_report_{DateTime.Now:yyyyMMdd}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportPaymentPdf(string? paymentMethod = null, DateTime? startDate = null, DateTime? endDate = null)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var reportData = payments
            .Where(p => (string.IsNullOrWhiteSpace(paymentMethod) || p.PaymentMethod.Contains(paymentMethod, StringComparison.OrdinalIgnoreCase)) &&
                        (!startDate.HasValue || p.PaymentDate >= startDate.Value) &&
                        (!endDate.HasValue || p.PaymentDate <= endDate.Value))
            .Select(p => new PaymentReportItemViewModel
            {
                Id = p.Id,
                TransactionReference = p.TransactionReference,
                InvoiceNumber = p.InvoiceNumber,
                CustomerName = p.CustomerName,
                PaymentDate = p.PaymentDate,
                AmountPaid = p.AmountPaid,
                PaymentMethod = p.PaymentMethod
            })
            .OrderByDescending(p => p.PaymentDate)
            .ToList();

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("DurgapuFinance").SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);
                        col.Item().Text("Payment Collections Report").FontSize(11).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(150).Column(col =>
                    {
                        col.Item().AlignRight().Text($"Date: {DateTime.Now:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.5f); // Txn Ref
                            columns.RelativeColumn(2f);   // Invoice #
                            columns.RelativeColumn(3f);   // Customer Name
                            columns.RelativeColumn(2.5f); // Date
                            columns.RelativeColumn(2f);   // Amount Paid
                            columns.RelativeColumn(2f);   // Method
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Txn Reference").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Invoice #").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Customer").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Date Received").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Amount Paid").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Method").Bold();
                        });

                        foreach (var item in reportData)
                        {
                            table.Cell().Padding(5).Text(item.TransactionReference);
                            table.Cell().Padding(5).Text(item.InvoiceNumber);
                            table.Cell().Padding(5).Text(item.CustomerName);
                            table.Cell().Padding(5).Text(item.PaymentDate.ToString("yyyy-MM-dd HH:mm"));
                            table.Cell().Padding(5).AlignRight().Text(item.AmountPaid.ToString("C2"));
                            table.Cell().Padding(5).Text(item.PaymentMethod);
                        }

                        // Totals Row
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("Grand Totals:").Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.AmountPaid).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("");
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(pdfBytes, "application/pdf", $"payment_report_{DateTime.Now:yyyyMMdd}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportRevenuePdf(DateTime? startDate = null, DateTime? endDate = null)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var baseUrl = _configuration["ApiSettings:BaseUrl"];
        using var client = new HttpClient();

        var invoices = await client.GetFromJsonAsync<List<InvoiceViewModel>>($"{baseUrl}/api/Invoice") ?? new();
        var payments = await client.GetFromJsonAsync<List<PaymentViewModel>>($"{baseUrl}/api/Payment") ?? new();

        var filteredInvoices = invoices
            .Where(i => (!startDate.HasValue || i.InvoiceDate >= startDate.Value) &&
                        (!endDate.HasValue || i.InvoiceDate <= endDate.Value) &&
                        !i.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var filteredPayments = payments
            .Where(p => (!startDate.HasValue || p.PaymentDate >= startDate.Value) &&
                        (!endDate.HasValue || p.PaymentDate <= endDate.Value))
            .ToList();

        var months = filteredInvoices.Select(i => i.InvoiceDate.ToString("yyyy-MM"))
            .Union(filteredPayments.Select(p => p.PaymentDate.ToString("yyyy-MM")))
            .Distinct()
            .OrderByDescending(m => m)
            .ToList();

        var reportData = months.Select(m =>
        {
            var monthlyInvoices = filteredInvoices.Where(i => i.InvoiceDate.ToString("yyyy-MM") == m).ToList();
            var monthlyPayments = filteredPayments.Where(p => p.PaymentDate.ToString("yyyy-MM") == m).ToList();

            var invoiced = monthlyInvoices.Sum(i => i.Amount);
            var collected = monthlyPayments.Sum(p => p.AmountPaid);

            return new RevenueReportItemViewModel
            {
                Period = m,
                InvoicedAmount = invoiced,
                CollectedAmount = collected,
                PendingAmount = invoiced - collected,
                InvoicesCount = monthlyInvoices.Count,
                PaymentsCount = monthlyPayments.Count
            };
        }).ToList();

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("DurgapuFinance").SemiBold().FontSize(16).FontColor(Colors.Blue.Medium);
                        col.Item().Text("Monthly Revenue Summary Report").FontSize(11).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(150).Column(col =>
                    {
                        col.Item().AlignRight().Text($"Date: {DateTime.Now:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(0.5f, Unit.Centimetre).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2.5f); // Period
                            columns.RelativeColumn(2f);   // Invoices Count
                            columns.RelativeColumn(2f);   // Payments Count
                            columns.RelativeColumn(2.5f); // Total Invoiced
                            columns.RelativeColumn(2.5f); // Total Collected
                            columns.RelativeColumn(2.5f); // Net Outstanding
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text("Billing Period").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Invoices Count").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Payments Count").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Total Invoiced").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Total Collected").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).AlignRight().Text("Outstanding Balance").Bold();
                        });

                        foreach (var item in reportData)
                        {
                            table.Cell().Padding(5).Text(item.Period);
                            table.Cell().Padding(5).AlignRight().Text(item.InvoicesCount.ToString());
                            table.Cell().Padding(5).AlignRight().Text(item.PaymentsCount.ToString());
                            table.Cell().Padding(5).AlignRight().Text(item.InvoicedAmount.ToString("C2"));
                            table.Cell().Padding(5).AlignRight().Text(item.CollectedAmount.ToString("C2"));
                            table.Cell().Padding(5).AlignRight().Text(item.PendingAmount.ToString("C2"));
                        }

                        // Totals Row
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).Text("Grand Totals:").Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.InvoicesCount).ToString()).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.PaymentsCount).ToString()).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.InvoicedAmount).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.CollectedAmount).ToString("C2")).Bold();
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(5).AlignRight().Text(reportData.Sum(x => x.PendingAmount).ToString("C2")).Bold();
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();

        return File(pdfBytes, "application/pdf", $"revenue_report_{DateTime.Now:yyyyMMdd}.pdf");
    }
}
