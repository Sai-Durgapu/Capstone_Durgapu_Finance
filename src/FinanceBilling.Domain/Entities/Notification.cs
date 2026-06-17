using System;
using FinanceBilling.Domain.Common;

namespace FinanceBilling.Domain.Entities;

public class Notification : BaseEntity
{
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "info"; // warning, success, info, danger
    public bool IsRead { get; set; } = false;
}
