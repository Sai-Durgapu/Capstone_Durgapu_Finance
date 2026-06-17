using System.Collections.Generic;

namespace FinanceBilling.Application.DTOs.Customer;

public class PaginatedCustomersDto
{
    public IEnumerable<CustomerDto> Customers { get; set; } = new List<CustomerDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}
