using FinanceBilling.Application.DTOs.Invoice;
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

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository)
    {
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
    }

    public async Task<IEnumerable<InvoiceDto>> GetAllAsync()
    {
        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();

        return invoices
            .Where(i => !i.IsDeleted)
            .Select(MapToDto);
    }

    public async Task<InvoiceDto?> GetByIdAsync(int id)
    {
        var invoices = await _invoiceRepository.GetAllWithCustomerAsync();
        var invoice = invoices.FirstOrDefault(i => i.Id == id);

        return invoice == null || invoice.IsDeleted
            ? null
            : MapToDto(invoice);
    }

    public async Task CreateAsync(CreateInvoiceDto dto)
    {
        var customer = await _customerRepository.GetByIdAsync(dto.CustomerId);

        if (customer == null || customer.IsDeleted)
        {
            throw new BusinessException("Customer is required before creating an invoice.");
        }

        var invoice = new Invoice
        {
            InvoiceNumber = dto.InvoiceNumber.Trim(),
            Amount = dto.Amount,
            InvoiceDate = dto.InvoiceDate,
            DueDate = dto.DueDate,
            CustomerId = dto.CustomerId,
            Status = string.IsNullOrWhiteSpace(dto.Status) 
                ? InvoiceStatus.Pending 
                : Enum.TryParse<InvoiceStatus>(dto.Status, true, out var parsedStatus) ? parsedStatus : InvoiceStatus.Pending
        };

        await _invoiceRepository.AddAsync(invoice);
        await _invoiceRepository.SaveChangesAsync();
    }

    public async Task UpdateAsync(int id, CreateInvoiceDto dto)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id)
            ?? throw new BusinessException("Invoice not found.");

        invoice.InvoiceNumber = dto.InvoiceNumber.Trim();
        invoice.Amount = dto.Amount;
        invoice.InvoiceDate = dto.InvoiceDate;
        invoice.DueDate = dto.DueDate;
        invoice.CustomerId = dto.CustomerId;
        if (!string.IsNullOrWhiteSpace(dto.Status) && Enum.TryParse<InvoiceStatus>(dto.Status, true, out var parsedStatus))
        {
            invoice.Status = parsedStatus;
        }
        invoice.ModifiedDate = DateTime.UtcNow;

        _invoiceRepository.Update(invoice);
        await _invoiceRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id)
            ?? throw new BusinessException("Invoice not found.");

        invoice.IsDeleted = true;
        invoice.ModifiedDate = DateTime.UtcNow;

        _invoiceRepository.Update(invoice);
        await _invoiceRepository.SaveChangesAsync();
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            Amount = invoice.Amount,
            Status = invoice.Status.ToString(),
            InvoiceDate = invoice.InvoiceDate,
            DueDate = invoice.DueDate,
            CustomerId = invoice.CustomerId,
            CustomerName = invoice.Customer?.Name ?? "N/A"
        };
    }
}
