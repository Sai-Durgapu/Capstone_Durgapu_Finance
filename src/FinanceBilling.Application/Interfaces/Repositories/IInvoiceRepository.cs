using FinanceBilling.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Interfaces.Repositories;

public interface IInvoiceRepository : IGenericRepository<Invoice>
{
    Task<IEnumerable<Invoice>> GetPendingInvoicesAsync();
    Task<IEnumerable<Invoice>> GetAllWithCustomerAsync();
}
