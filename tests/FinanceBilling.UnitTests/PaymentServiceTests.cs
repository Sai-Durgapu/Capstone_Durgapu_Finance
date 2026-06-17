using FinanceBilling.Application.DTOs.Payment;
using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Application.Services;
using FinanceBilling.Domain.Common;
using FinanceBilling.Domain.Entities;
using FinanceBilling.Domain.Enums;
using FinanceBilling.Domain.Exceptions;

namespace FinanceBilling.UnitTests;

public class PaymentServiceTests
{
    [Fact]
    public async Task CreateAsync_WhenPaymentCompletesInvoice_MarksInvoicePaid()
    {
        var invoice = new Invoice
        {
            Id = 1,
            Amount = 1000m,
            Status = InvoiceStatus.Pending
        };
        var invoiceRepository = new FakeInvoiceRepository([invoice]);
        var paymentRepository = new FakePaymentRepository();
        var service = new PaymentService(paymentRepository, invoiceRepository);

        await service.CreateAsync(new CreatePaymentDto
        {
            InvoiceId = 1,
            AmountPaid = 1000m,
            PaymentDate = DateTime.UtcNow,
            TransactionReference = "TXN-001",
            PaymentMethod = "UPI"
        });

        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        Assert.Single(paymentRepository.Items);
        Assert.True(paymentRepository.SaveChangesCalled);
    }

    [Fact]
    public async Task CreateAsync_WhenPaymentExceedsBalance_ThrowsBusinessException()
    {
        var invoice = new Invoice
        {
            Id = 1,
            Amount = 500m,
            Status = InvoiceStatus.Pending
        };
        var service = new PaymentService(
            new FakePaymentRepository(),
            new FakeInvoiceRepository([invoice]));

        await Assert.ThrowsAsync<BusinessException>(() =>
            service.CreateAsync(new CreatePaymentDto
            {
                InvoiceId = 1,
                AmountPaid = 600m,
                PaymentDate = DateTime.UtcNow,
                TransactionReference = "TXN-002",
                PaymentMethod = "Card"
            }));
    }

    private class FakeInvoiceRepository
        : FakeRepository<Invoice>,
          IInvoiceRepository
    {
        public FakeInvoiceRepository(IEnumerable<Invoice> items)
            : base(items)
        {
        }

        public Task<IEnumerable<Invoice>> GetPendingInvoicesAsync()
        {
            return Task.FromResult(Items.Where(i => i.Status == InvoiceStatus.Pending));
        }

        public Task<IEnumerable<Invoice>> GetAllWithCustomerAsync()
        {
            return Task.FromResult(Items.Where(i => !i.IsDeleted));
        }
    }

    private class FakePaymentRepository
        : FakeRepository<Payment>,
          IPaymentRepository
    {
        public Task<decimal> GetTotalPaymentsAsync()
        {
            return Task.FromResult(Items.Sum(p => p.AmountPaid));
        }

        public Task<IEnumerable<Payment>> GetAllWithInvoiceAndCustomerAsync()
        {
            return Task.FromResult(Items.Where(p => !p.IsDeleted));
        }
    }

    private abstract class FakeRepository<T>
        : IGenericRepository<T>
        where T : BaseEntity
    {
        protected FakeRepository()
            : this([])
        {
        }

        protected FakeRepository(IEnumerable<T> items)
        {
            Items = items.ToList();
        }

        public List<T> Items { get; }

        public bool SaveChangesCalled { get; private set; }

        public Task<IEnumerable<T>> GetAllAsync()
        {
            return Task.FromResult<IEnumerable<T>>(Items);
        }

        public Task<T?> GetByIdAsync(int id)
        {
            return Task.FromResult(Items.FirstOrDefault(item => item.Id == id));
        }

        public Task AddAsync(T entity)
        {
            Items.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(T entity)
        {
        }

        public void Delete(T entity)
        {
            Items.Remove(entity);
        }

        public Task SaveChangesAsync()
        {
            SaveChangesCalled = true;
            return Task.CompletedTask;
        }
    }
}
