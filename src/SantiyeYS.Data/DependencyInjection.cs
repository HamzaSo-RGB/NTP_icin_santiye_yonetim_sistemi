using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.Core.Interfaces;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Repositories;

namespace SantiyeYS.Data;

/// <summary>
/// Data katmanı bağımlılık enjeksiyonu (DI) uzantı metotları.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Veritabanı bağlamı, Unit of Work ve Repository servislerini DI konteynerine kaydeder.
    /// </summary>
    public static IServiceCollection AddDataServices(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
            });
        });

        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
