using FinanceBilling.Application.DTOs.Customer;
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

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;

    public CustomerService(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<IEnumerable<CustomerDto>> GetAllAsync()
    {
        var customers = await _customerRepository.GetAllAsync();

        return customers
            .Where(c => !c.IsDeleted)
            .Select(MapToDto);
    }

    public async Task<CustomerDto?> GetByIdAsync(int id)
    {
        var customer = await _customerRepository.GetByIdAsync(id);

        return customer == null || customer.IsDeleted
            ? null
            : MapToDto(customer);
    }

    public async Task CreateAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            CustomerCode = dto.CustomerCode.Trim(),
            Name = dto.Name.Trim(),
            Email = dto.Email.Trim(),
            Phone = dto.Phone.Trim(),
            Address = dto.Address.Trim(),
            Type = string.IsNullOrWhiteSpace(dto.Type) 
                ? CustomerType.Individual 
                : Enum.TryParse<CustomerType>(dto.Type, true, out var parsedType) ? parsedType : CustomerType.Individual
        };

        await _customerRepository.AddAsync(customer);
        await _customerRepository.SaveChangesAsync();
    }

    public async Task UpdateAsync(int id, CreateCustomerDto dto)
    {
        var customer = await _customerRepository.GetByIdAsync(id)
            ?? throw new BusinessException("Customer not found.");

        customer.CustomerCode = dto.CustomerCode.Trim();
        customer.Name = dto.Name.Trim();
        customer.Email = dto.Email.Trim();
        customer.Phone = dto.Phone.Trim();
        customer.Address = dto.Address.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Type) && Enum.TryParse<CustomerType>(dto.Type, true, out var parsedType))
        {
            customer.Type = parsedType;
        }
        customer.ModifiedDate = DateTime.UtcNow;

        _customerRepository.Update(customer);
        await _customerRepository.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var customer = await _customerRepository.GetByIdAsync(id)
            ?? throw new BusinessException("Customer not found.");

        customer.IsDeleted = true;
        customer.ModifiedDate = DateTime.UtcNow;

        _customerRepository.Update(customer);
        await _customerRepository.SaveChangesAsync();
    }

    public async Task<PaginatedCustomersDto> GetFilteredAsync(string? search, string? sortBy, string? sortOrder, int pageNumber, int pageSize)
    {
        var customers = await _customerRepository.GetAllAsync();
        var query = customers.Where(c => !c.IsDeleted);

        // Search
        if (!string.IsNullOrWhiteSpace(search))
        {
            var cleanSearch = search.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(cleanSearch) ||
                c.CustomerCode.ToLower().Contains(cleanSearch) ||
                c.Email.ToLower().Contains(cleanSearch) ||
                c.Phone.ToLower().Contains(cleanSearch) ||
                c.Address.ToLower().Contains(cleanSearch));
        }

        // Sort
        bool isDescending = sortOrder?.ToLower() == "desc";
        query = (sortBy?.ToLower()) switch
        {
            "code" => isDescending ? query.OrderByDescending(c => c.CustomerCode) : query.OrderBy(c => c.CustomerCode),
            "name" => isDescending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name),
            "email" => isDescending ? query.OrderByDescending(c => c.Email) : query.OrderBy(c => c.Email),
            "phone" => isDescending ? query.OrderByDescending(c => c.Phone) : query.OrderBy(c => c.Phone),
            "address" => isDescending ? query.OrderByDescending(c => c.Address) : query.OrderBy(c => c.Address),
            "type" => isDescending ? query.OrderByDescending(c => c.Type) : query.OrderBy(c => c.Type),
            "created" => isDescending ? query.OrderByDescending(c => c.CreatedDate) : query.OrderBy(c => c.CreatedDate),
            _ => isDescending ? query.OrderByDescending(c => c.Id) : query.OrderBy(c => c.Id)
        };

        var totalCount = query.Count();
        var pagedItems = query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(MapToDto)
            .ToList();

        return new PaginatedCustomersDto
        {
            Customers = pagedItems,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private static CustomerDto MapToDto(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            CustomerCode = customer.CustomerCode,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            Type = customer.Type.ToString()
        };
    }
}
