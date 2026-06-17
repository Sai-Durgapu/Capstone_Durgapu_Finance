using FinanceBilling.Application.DTOs.Dashboard;
using FinanceBilling.Application.Interfaces;
using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentRepository _paymentRepository;

    public DashboardService(
        ICustomerRepository customerRepository,
        IInvoiceRepository invoiceRepository,
        IPaymentRepository paymentRepository)
    {
        _customerRepository = customerRepository;
        _invoiceRepository = invoiceRepository;
        _paymentRepository = paymentRepository;
    }

    public async Task<DashboardDto> GetDashboardAsync()
    {
        var customers = await _customerRepository.GetAllAsync();
        var activeCustomers = customers.Where(c => !c.IsDeleted).ToList();

        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var activeInvoices = invoices.Where(i => !i.IsDeleted).ToList();

        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();
        var activePayments = payments.Where(p => !p.IsDeleted).ToList();

        var totalRevenue = activeInvoices.Sum(i => i.Amount);
        var collectedRevenue = activePayments.Sum(p => p.AmountPaid);
        var pendingRevenue = totalRevenue - collectedRevenue;

        var currentDate = DateTime.UtcNow;
        var overdueCount = activeInvoices.Count(i =>
            i.Status == InvoiceStatus.Overdue ||
            ((i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.PartiallyPaid) &&
            i.DueDate < currentDate));

        var paidCount = activeInvoices.Count(i => i.Status == InvoiceStatus.Paid);
        var unpaidCount = activeInvoices.Count(i => i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.PartiallyPaid || i.Status == InvoiceStatus.Overdue);

        // Recent Payments
        var recentPayments = activePayments
            .OrderByDescending(p => p.PaymentDate)
            .Take(5)
            .Select(p => new RecentPaymentDto
            {
                Id = p.Id,
                InvoiceId = p.InvoiceId,
                InvoiceNumber = p.Invoice?.InvoiceNumber ?? "N/A",
                CustomerName = p.Invoice?.Customer?.Name ?? "N/A",
                AmountPaid = p.AmountPaid,
                PaymentDate = p.PaymentDate,
                PaymentMethod = p.PaymentMethod
            })
            .ToList();

        // Recent Invoices
        var recentInvoices = activeInvoices
            .OrderByDescending(i => i.InvoiceDate)
            .Take(5)
            .Select(i => new RecentInvoiceDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                CustomerName = i.Customer?.Name ?? "N/A",
                Amount = i.Amount,
                InvoiceDate = i.InvoiceDate,
                DueDate = i.DueDate,
                Status = i.Status.ToString()
            })
            .ToList();

        // Revenue Trends (Last 6 Months)
        var last6Months = Enumerable.Range(0, 6)
            .Select(i => currentDate.AddMonths(-i))
            .Select(d => new { Year = d.Year, Month = d.Month, Name = d.ToString("MMM yyyy") })
            .Reverse()
            .ToList();

        var revenueTrends = new List<MonthlyRevenueDto>();
        foreach (var m in last6Months)
        {
            var rev = activePayments
                .Where(p => p.PaymentDate.Year == m.Year && p.PaymentDate.Month == m.Month)
                .Sum(p => p.AmountPaid);

            revenueTrends.Add(new MonthlyRevenueDto
            {
                MonthName = m.Name,
                Revenue = rev
            });
        }

        // Invoice Status Distribution (treating overdue as a separate status)
        var statusOrder = new List<string> { "Paid", "Pending", "PartiallyPaid", "Overdue", "Cancelled" };
        var statusDistribution = activeInvoices
            .Select(i => {
                bool isOverdue = i.Status == InvoiceStatus.Overdue || ((i.Status == InvoiceStatus.Pending || i.Status == InvoiceStatus.PartiallyPaid) && i.DueDate.Date < DateTime.Today);
                return isOverdue ? "Overdue" : i.Status.ToString();
            })
            .GroupBy(s => s)
            .Select(g => new InvoiceStatusDistributionDto
            {
                Status = g.Key,
                Count = g.Count()
            })
            .OrderBy(dto => statusOrder.IndexOf(dto.Status))
            .ToList();

        return new DashboardDto
        {
            TotalCustomers = activeCustomers.Count,
            TotalInvoices = activeInvoices.Count,
            TotalPayments = activePayments.Count,
            TotalRevenue = totalRevenue,
            PendingRevenue = pendingRevenue,
            OverdueInvoices = overdueCount,
            PaidInvoices = paidCount,
            UnpaidInvoices = unpaidCount,
            RecentPayments = recentPayments,
            RecentInvoices = recentInvoices,
            RevenueTrends = revenueTrends,
            InvoiceStatusDistribution = statusDistribution
        };
    }

    public async Task<RevenueSummaryDto> GetRevenueSummaryAsync()
    {
        var invoices = await _invoiceRepository.GetAllAsync();
        var collectedRevenue = await _paymentRepository.GetTotalPaymentsAsync();
        var totalRevenue = invoices.Where(i => !i.IsDeleted).Sum(i => i.Amount);

        return new RevenueSummaryDto
        {
            TotalRevenue = totalRevenue,
            CollectedRevenue = collectedRevenue,
            PendingRevenue = totalRevenue - collectedRevenue
        };
    }
}
