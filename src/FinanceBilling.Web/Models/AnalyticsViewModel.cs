using System.Collections.Generic;

namespace FinanceBilling.Web.Models;

public class AnalyticsViewModel
{
    public List<MonthlyRevenueAnalyticsViewModel> MonthlyRevenue { get; set; } = new();
    public List<YearlyRevenueAnalyticsViewModel> YearlyRevenue { get; set; } = new();
    public List<CustomerRevenueRankingViewModel> CustomerRevenueRanking { get; set; } = new();
    public List<PaymentMethodTrendViewModel> PaymentMethodTrends { get; set; } = new();
    public decimal RevenueGrowthPercentage { get; set; }
}

public class MonthlyRevenueAnalyticsViewModel
{
    public string YearMonth { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class YearlyRevenueAnalyticsViewModel
{
    public int Year { get; set; }
    public decimal Amount { get; set; }
}

public class CustomerRevenueRankingViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public decimal TotalPaid { get; set; }
    public int InvoiceCount { get; set; }
}

public class PaymentMethodTrendViewModel
{
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int Count { get; set; }
}
