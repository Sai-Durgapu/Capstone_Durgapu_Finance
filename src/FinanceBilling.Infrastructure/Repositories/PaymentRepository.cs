using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Domain.Entities;
using FinanceBilling.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanceBilling.Infrastructure.Repositories;

public class PaymentRepository : GenericRepository<Payment>, IPaymentRepository
{
    public PaymentRepository(FinanceDbContext context) : base(context)
    {
    }

    public async Task<decimal> GetTotalPaymentsAsync()
    {
        return await _context.Payments
            .Where(p => !p.IsDeleted)
            .SumAsync(p => p.AmountPaid);
    }

    public async Task<IEnumerable<Payment>> GetAllWithInvoiceAndCustomerAsync()
    {
        return await _context.Payments
            .Include(p => p.Invoice)
                .ThenInclude(i => i!.Customer)
            .Where(p => !p.IsDeleted)
            .ToListAsync();
    }
}
