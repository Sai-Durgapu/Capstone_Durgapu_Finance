using FinanceBilling.Application.Interfaces.Repositories;
using FinanceBilling.Infrastructure.Data;
using FinanceBilling.Infrastructure.Identity;
using FinanceBilling.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FinanceBilling.Infrastructure.Security;

namespace FinanceBilling.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<FinanceDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<FinanceDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<ICustomerRepository, CustomerRepository>();

        services.AddScoped<IInvoiceRepository, InvoiceRepository>();

        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<JwtTokenGenerator>();

        return services;
    }
}
