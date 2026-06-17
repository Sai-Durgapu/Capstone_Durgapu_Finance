using System;
using System.Collections.Generic;

namespace FinanceBilling.Application.DTOs.Analytics;

public class AnalyticsDto
{
    public List<MonthlyRevenueAnalyticsDto> MonthlyRevenue { get; set; } = new();
    public List<YearlyRevenueAnalyticsDto> YearlyRevenue { get; set; } = new();
    public List<CustomerRevenueRankingDto> CustomerRevenueRanking { get; set; } = new();
    public List<PaymentMethodTrendDto> PaymentMethodTrends { get; set; } = new();
    public decimal RevenueGrowthPercentage { get; set; }
}

public class MonthlyRevenueAnalyticsDto
{
    public string YearMonth { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class YearlyRevenueAnalyticsDto
{
    public int Year { get; set; }
    public decimal Amount { get; set; }
}

public class CustomerRevenueRankingDto
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public decimal TotalPaid { get; set; }
    public int InvoiceCount { get; set; }
}

public class PaymentMethodTrendDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int Count { get; set; }
}
