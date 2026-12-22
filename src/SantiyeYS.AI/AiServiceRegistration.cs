using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.AI;

/// <summary>
/// AI servislerini uygulama bağımlılıklarına kaydeder.
/// </summary>
public static class AiServiceRegistration
{
    /// <summary>API anahtarı varsa Gemini, yoksa çevrimdışı örnek servisini seçer.</summary>
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddHttpClient<GeminiAiService>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddScoped<FakeAiService>();
        bool hasApiKey = !string.IsNullOrWhiteSpace(configuration["AiSettings:ApiKey"]);
        services.AddScoped<IAiService>(provider => hasApiKey
            ? provider.GetRequiredService<GeminiAiService>()
            : provider.GetRequiredService<FakeAiService>());
        return services;
    }
}
