using ERP_Toolkit.Application.Common.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ERP_Toolkit.Application;

// This static class is the Application layer's self-registration.
// It tells the DI container everything the Application layer needs.
// The API layer just calls AddApplication() — it doesn't need to know the details.

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // MediatR scans the assembly and registers all IRequestHandler<,> automatically.
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // AutoMapper scans the assembly and registers all Profile classes automatically.
        services.AddAutoMapper(assembly);

        // FluentValidation scans and registers all AbstractValidator<> classes.
        services.AddValidatorsFromAssembly(assembly);

        // Register the validation pipeline behavior.
        // Every command/query now passes through ValidationBehavior before its handler.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}