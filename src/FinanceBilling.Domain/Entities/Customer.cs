using System.ComponentModel.DataAnnotations;
using FinanceBilling.Domain.Common;
using FinanceBilling.Domain.Enums;

namespace FinanceBilling.Domain.Entities;

public class Customer : BaseEntity
{
    public string CustomerCode { get; set; } = string.Empty;
    [Required]
    public string Name { get; set; } = string.Empty;
    [Required]
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public CustomerType Type { get; set; } = CustomerType.Individual;
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}