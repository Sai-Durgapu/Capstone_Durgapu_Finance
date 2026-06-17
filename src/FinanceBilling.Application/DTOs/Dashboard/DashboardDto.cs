using System;
using System.Collections.Generic;

namespace FinanceBilling.Application.DTOs.Dashboard;

public class DashboardDto
{
    public int TotalCustomers { get; set; }
    public int TotalInvoices { get; set; }
    public int TotalPayments { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal PendingRevenue { get; set; }
    public int OverdueInvoices { get; set; }
    public int PaidInvoices { get; set; }
    public int UnpaidInvoices { get; set; }

    public List<RecentPaymentDto> RecentPayments { get; set; } = new();
    public List<RecentInvoiceDto> RecentInvoices { get; set; } = new();

    public List<MonthlyRevenueDto> RevenueTrends { get; set; } = new();
    public List<InvoiceStatusDistributionDto> InvoiceStatusDistribution { get; set; } = new();
}

public class RecentPaymentDto
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}

public class RecentInvoiceDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;

    public bool IsOverdue => Status == "Overdue" || ((Status == "Pending" || Status == "PartiallyPaid") && DueDate.Date < DateTime.Today);
    public string StatusDisplay => IsOverdue ? "Overdue" : Status;
}

public class MonthlyRevenueDto
{
    public string MonthName { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class InvoiceStatusDistributionDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}