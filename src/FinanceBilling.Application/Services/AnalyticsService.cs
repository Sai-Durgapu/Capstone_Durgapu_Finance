using FinanceBilling.Application.DTOs.Analytics;
using FinanceBilling.Application.Interfaces;
using FinanceBilling.Application.Interfaces.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentRepository _paymentRepository;

    public AnalyticsService(
        ICustomerRepository customerRepository,
        IInvoiceRepository invoiceRepository,
        IPaymentRepository paymentRepository)
    {
        _customerRepository = customerRepository;
        _invoiceRepository = invoiceRepository;
        _paymentRepository = paymentRepository;
    }

    public async Task<AnalyticsDto> GetAnalyticsAsync()
    {
        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();
        var activePayments = payments.Where(p => !p.IsDeleted).ToList();

        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var activeInvoices = invoices.Where(i => !i.IsDeleted).ToList();

        // 1. Monthly Revenue (Current and Past Year Months)
        var monthlyRevenue = activePayments
            .GroupBy(p => new { Year = p.PaymentDate.Year, Month = p.PaymentDate.Month })
            .Select(g => new MonthlyRevenueAnalyticsDto
            {
                YearMonth = $"{g.Key.Year}-{g.Key.Month:D2}",
                Amount = g.Sum(p => p.AmountPaid)
            })
            .OrderBy(m => m.YearMonth)
            .ToList();

        // 2. Yearly Revenue
        var yearlyRevenue = activePayments
            .GroupBy(p => p.PaymentDate.Year)
            .Select(g => new YearlyRevenueAnalyticsDto
            {
                Year = g.Key,
                Amount = g.Sum(p => p.AmountPaid)
            })
            .OrderBy(y => y.Year)
            .ToList();

        // 3. Customer Revenue Ranking
        var customerRevenueRanking = activeInvoices
            .GroupBy(i => new { Id = i.CustomerId, Code = i.Customer?.CustomerCode ?? "N/A", Name = i.Customer?.Name ?? "N/A" })
            .Select(g =>
            {
                var totalPaid = activePayments
                    .Where(p => p.Invoice?.CustomerId == g.Key.Id)
                    .Sum(p => p.AmountPaid);

                return new CustomerRevenueRankingDto
                {
                    CustomerCode = g.Key.Code,
                    CustomerName = g.Key.Name,
                    TotalPaid = totalPaid,
                    InvoiceCount = g.Count()
                };
            })
            .OrderByDescending(r => r.TotalPaid)
            .ToList();

        // 4. Payment Method Trends
        var paymentMethodTrends = activePayments
            .GroupBy(p => string.IsNullOrWhiteSpace(p.PaymentMethod) ? "Unknown" : p.PaymentMethod)
            .Select(g => new PaymentMethodTrendDto
            {
                PaymentMethod = g.Key,
                TotalAmount = g.Sum(p => p.AmountPaid),
                Count = g.Count()
            })
            .OrderByDescending(t => t.TotalAmount)
            .ToList();

        // 5. Revenue Growth %
        var now = DateTime.UtcNow;
        var currentMonthRevenue = activePayments
            .Where(p => p.PaymentDate.Year == now.Year && p.PaymentDate.Month == now.Month)
            .Sum(p => p.AmountPaid);

        var prevMonthDate = now.AddMonths(-1);
        var prevMonthRevenue = activePayments
            .Where(p => p.PaymentDate.Year == prevMonthDate.Year && p.PaymentDate.Month == prevMonthDate.Month)
            .Sum(p => p.AmountPaid);

        decimal growthPercentage = 0;
        if (prevMonthRevenue > 0)
        {
            growthPercentage = ((currentMonthRevenue - prevMonthRevenue) / prevMonthRevenue) * 100;
        }
        else if (currentMonthRevenue > 0)
        {
            growthPercentage = 100; // 100% growth from 0
        }

        return new AnalyticsDto
        {
            MonthlyRevenue = monthlyRevenue,
            YearlyRevenue = yearlyRevenue,
            CustomerRevenueRanking = customerRevenueRanking,
            PaymentMethodTrends = paymentMethodTrends,
            RevenueGrowthPercentage = Math.Round(growthPercentage, 2)
        };
    }
}
