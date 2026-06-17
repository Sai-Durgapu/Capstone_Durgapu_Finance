namespace FinanceBilling.Domain.Enums;

public enum InvoiceStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Cancelled = 4,
    Overdue = 5
}