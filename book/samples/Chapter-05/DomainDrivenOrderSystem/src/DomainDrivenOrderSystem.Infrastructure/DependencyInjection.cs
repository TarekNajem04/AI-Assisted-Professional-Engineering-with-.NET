using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Application.Customers;
using DomainDrivenOrderSystem.Application.Orders;
using DomainDrivenOrderSystem.Infrastructure.Events;
using DomainDrivenOrderSystem.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace DomainDrivenOrderSystem.Infrastructure;

public static class DependencyInjection {
    public static IServiceCollection AddOrderSystem(this IServiceCollection services) {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<InMemoryOrderRepository>();
        services.AddSingleton<IOrderRepository>(sp => sp.GetRequiredService<InMemoryOrderRepository>());
        services.AddSingleton<InMemoryCustomerRepository>();
        services.AddSingleton<ICustomerRepository>(sp => sp.GetRequiredService<InMemoryCustomerRepository>());
        services.AddSingleton<InMemoryDomainEventPublisher>();
        services.AddSingleton<IDomainEventPublisher>(sp => sp.GetRequiredService<InMemoryDomainEventPublisher>());

        services.AddScoped<OrderService>();
        services.AddScoped<CustomerService>();
        return services;
    }
}
