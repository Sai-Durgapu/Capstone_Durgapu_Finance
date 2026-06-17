using System;

namespace FinanceBilling.Web.Models;

public class InvoiceViewModel
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending";
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public bool IsOverdue => Status == "Overdue" || ((Status == "Pending" || Status == "PartiallyPaid") && DueDate.Date < DateTime.Today);
    public string StatusDisplay => IsOverdue ? "Overdue" : Status;
}