using ERP_Toolkit.Domain.Interfaces;
using ERP_Toolkit.Infrastructure.Persistence;
using ERP_Toolkit.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ERP_Toolkit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register EF Core with SQL Server.
        // AddDbContext registers it as Scoped by default — one instance per HTTP request.
        // This is correct because DbContext is NOT thread-safe.
        services.AddDbContext<ErpToolkitDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("ErpDatabase"),
                b => b.MigrationsAssembly("ERP_Toolkit.Infrastructure") // Migrations live here
            )
        );

        // Register repository: when anyone asks for IErpModuleRepository,
        // give them an ErpModuleRepository. Scoped = one per HTTP request.
        services.AddScoped<IErpModuleRepository, ErpModuleRepository>();

        return services;
    }
}