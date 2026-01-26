using ElsaStateMachine.Core.Services;
using ElsaStateMachine.Core.Services.Domain;
using ElsaStateMachine.Core.Services.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace ElsaStateMachine.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCoreDomainServices(this IServiceCollection services)
    {
        // Repositories
        services.AddSingleton<ICarrierRepository, InMemoryCarrierRepository>();
        services.AddSingleton<IJobRepository, InMemoryJobRepository>();
        services.AddSingleton<IWaferRepository, InMemoryWaferRepository>();
        
        // Domain Services
        services.AddScoped<CarrierDomainService>();
        services.AddScoped<JobDomainService>();
        services.AddScoped<WaferDomainService>();
        
        return services;
    }
}
