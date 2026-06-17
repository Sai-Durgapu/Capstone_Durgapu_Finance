using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Domain.Entities;
using FinanceBilling.Domain.Enums;
using FinanceBilling.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanceBilling.Infrastructure.Repositories;

public class InvoiceRepository : GenericRepository<Invoice>, IInvoiceRepository
{
    public InvoiceRepository(FinanceDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<Invoice>> GetPendingInvoicesAsync()
    {
        return await _context.Invoices
            .Include(i => i.Customer)
            .Where(i => i.Status == InvoiceStatus.Pending && !i.IsDeleted)
            .ToListAsync();
    }

    public async Task<IEnumerable<Invoice>> GetAllWithCustomerAsync()
    {
        return await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Payments)
            .Where(i => !i.IsDeleted)
            .ToListAsync();
    }
}
