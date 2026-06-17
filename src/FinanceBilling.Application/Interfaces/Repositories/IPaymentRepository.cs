using FinanceBilling.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Interfaces.Repositories;

public interface IPaymentRepository : IGenericRepository<Payment>
{
    Task<decimal> GetTotalPaymentsAsync();
    Task<IEnumerable<Payment>> GetAllWithInvoiceAndCustomerAsync();
}
