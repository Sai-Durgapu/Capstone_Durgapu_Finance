using FinanceBilling.Application.DTOs.Payment;

namespace FinanceBilling.Application.Interfaces;

public interface IPaymentService
{
    Task<IEnumerable<PaymentDto>> GetAllAsync();
    Task<PaymentDto?> GetByIdAsync(int id);
    Task CreateAsync(CreatePaymentDto dto);
    Task UpdateAsync(int id, CreatePaymentDto dto);
    Task DeleteAsync(int id);
}
