using FinanceBilling.Application.DTOs.Customer;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Interfaces;

public interface ICustomerService
{
    Task<IEnumerable<CustomerDto>> GetAllAsync();
    Task<CustomerDto?> GetByIdAsync(int id);
    Task CreateAsync(CreateCustomerDto dto);
    Task UpdateAsync(int id, CreateCustomerDto dto);
    Task DeleteAsync(int id);
    Task<PaginatedCustomersDto> GetFilteredAsync(string? search, string? sortBy, string? sortOrder, int pageNumber, int pageSize);
}