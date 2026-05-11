
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Infrastructure.Csv;
using MaxInno.BankService.Infrastructure.Persistence;
using MaxInno.BankService.Infrastructure.Persistence.Repositories;

namespace MaxInno.BankService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddSingleton<ICsvTransactionParser, CsvTransactionParser>();

        return services;
    }
}
