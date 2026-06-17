using System;
using System.Collections.Generic;

namespace FinanceBilling.Web.Models;

public class CustomerReportItemViewModel
{
    public string CustomerCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int TotalInvoices { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal OutstandingAmount { get; set; }
}

public class InvoiceReportItemViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;

    public bool IsOverdue => Status == "Overdue" || ((Status == "Pending" || Status == "PartiallyPaid") && DueDate.Date < DateTime.Today);
    public string StatusDisplay => IsOverdue ? "Overdue" : Status;
}

public class PaymentReportItemViewModel
{
    public int Id { get; set; }
    public string TransactionReference { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public decimal AmountPaid { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}

public class RevenueReportItemViewModel
{
    public string Period { get; set; } = string.Empty;
    public decimal InvoicedAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public int InvoicesCount { get; set; }
    public int PaymentsCount { get; set; }
}
