using FinanceBilling.Application.DTOs.Payment;
using FinanceBilling.Application.Interfaces;
using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Domain.Entities;
using FinanceBilling.Domain.Enums;
using FinanceBilling.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinanceBilling.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IInvoiceRepository _invoiceRepository;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IInvoiceRepository invoiceRepository)
    {
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
    }

    public async Task<IEnumerable<PaymentDto>> GetAllAsync()
    {
        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();

        return payments
            .Where(p => !p.IsDeleted)
            .Select(MapToDto);
    }

    public async Task<PaymentDto?> GetByIdAsync(int id)
    {
        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();
        var payment = payments.FirstOrDefault(p => p.Id == id);

        return payment == null || payment.IsDeleted
            ? null
            : MapToDto(payment);
    }

    public async Task CreateAsync(CreatePaymentDto dto)
    {
        // Fetch invoice including its payments
        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var invoice = invoices.FirstOrDefault(i => i.Id == dto.InvoiceId)
            ?? throw new BusinessException("Invoice not found.");

        if (invoice.IsDeleted)
        {
            throw new BusinessException("Invoice not found.");
        }

        var existingPayments = invoice.Payments
            .Where(p => !p.IsDeleted)
            .Sum(p => p.AmountPaid);

        if (existingPayments + dto.AmountPaid > invoice.Amount)
        {
            throw new BusinessException("Payment amount exceeds invoice balance.");
        }

        var payment = new Payment
        {
            InvoiceId = dto.InvoiceId,
            AmountPaid = dto.AmountPaid,
            PaymentDate = dto.PaymentDate,
            TransactionReference = dto.TransactionReference.Trim(),
            PaymentMethod = dto.PaymentMethod.Trim()
        };

        await _paymentRepository.AddAsync(payment);

        var totalPaid = existingPayments + dto.AmountPaid;
        invoice.Status = totalPaid == invoice.Amount
            ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;
        invoice.ModifiedDate = DateTime.UtcNow;

        _invoiceRepository.Update(invoice);
        await _paymentRepository.SaveChangesAsync();
    }

    public async Task UpdateAsync(int id, CreatePaymentDto dto)
    {
        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();
        var payment = payments.FirstOrDefault(p => p.Id == id)
            ?? throw new BusinessException("Payment not found.");

        if (payment.IsDeleted)
        {
            throw new BusinessException("Payment not found.");
        }

        // Fetch invoice including its payments to adjust invoice status
        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var invoice = invoices.FirstOrDefault(i => i.Id == dto.InvoiceId)
            ?? throw new BusinessException("Invoice not found.");

        var existingPaymentsExceptThis = invoice.Payments
            .Where(p => !p.IsDeleted && p.Id != id)
            .Sum(p => p.AmountPaid);

        if (existingPaymentsExceptThis + dto.AmountPaid > invoice.Amount)
        {
            throw new BusinessException("Payment amount exceeds invoice balance.");
        }

        payment.InvoiceId = dto.InvoiceId;
        payment.AmountPaid = dto.AmountPaid;
        payment.PaymentDate = dto.PaymentDate;
        payment.TransactionReference = dto.TransactionReference.Trim();
        payment.PaymentMethod = dto.PaymentMethod.Trim();
        payment.ModifiedDate = DateTime.UtcNow;

        _paymentRepository.Update(payment);

        var totalPaid = existingPaymentsExceptThis + dto.AmountPaid;
        invoice.Status = totalPaid == invoice.Amount
            ? InvoiceStatus.Paid
            : (totalPaid > 0 ? InvoiceStatus.PartiallyPaid : InvoiceStatus.Pending);
        invoice.ModifiedDate = DateTime.UtcNow;

        _invoiceRepository.Update(invoice);
        await _paymentRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var payments = await _paymentRepository.GetAllWithInvoiceAndCustomerAsync();
        var payment = payments.FirstOrDefault(p => p.Id == id)
            ?? throw new BusinessException("Payment not found.");

        if (payment.IsDeleted)
        {
            throw new BusinessException("Payment not found.");
        }

        payment.IsDeleted = true;
        payment.ModifiedDate = DateTime.UtcNow;
        _paymentRepository.Update(payment);

        // Update corresponding invoice status
        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var invoice = invoices.FirstOrDefault(i => i.Id == payment.InvoiceId);
        if (invoice != null)
        {
            var remainingPayments = invoice.Payments
                .Where(p => !p.IsDeleted && p.Id != id)
                .Sum(p => p.AmountPaid);

            invoice.Status = remainingPayments == invoice.Amount
                ? InvoiceStatus.Paid
                : (remainingPayments > 0 ? InvoiceStatus.PartiallyPaid : InvoiceStatus.Pending);
            invoice.ModifiedDate = DateTime.UtcNow;
            _invoiceRepository.Update(invoice);
        }

        await _paymentRepository.SaveChangesAsync();
    }

    private static PaymentDto MapToDto(Payment payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            InvoiceId = payment.InvoiceId,
            InvoiceNumber = payment.Invoice?.InvoiceNumber ?? "N/A",
            CustomerName = payment.Invoice?.Customer?.Name ?? "N/A",
            AmountPaid = payment.AmountPaid,
            PaymentDate = payment.PaymentDate,
            TransactionReference = payment.TransactionReference,
            PaymentMethod = payment.PaymentMethod
        };
    }
}
