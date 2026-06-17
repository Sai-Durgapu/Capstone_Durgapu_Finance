using FinanceBilling.Domain.Entities;

namespace FinanceBilling.Application.Interfaces.Repositories;

public interface ICustomerRepository
    : IGenericRepository<Customer>
{
    Task<Customer?> GetCustomerWithInvoicesAsync(int id);
}
