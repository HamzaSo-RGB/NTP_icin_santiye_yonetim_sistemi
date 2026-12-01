using DevExpress.LookAndFeel;
using DevExpress.Skins;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.Business;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Seed;
using SantiyeYS.UI.Forms;

namespace SantiyeYS.UI;

internal static class Program
{
    /// <summary>
    /// Uygulamanın ana giriş noktası.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // DevExpress Skin desteğini etkinleştir
        SkinManager.EnableFormSkins();
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

        // Yapılandırma dosyasını yükle (appsettings.json & appsettings.Development.json)
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Server=(localdb)\\mssqllocaldb;Database=SantiyeYS_Db;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        // Dependency Injection (DI) Konteynerini kur
        var services = new ServiceCollection();

        // Katmanlı mimariye uygun Business ve Data servislerini bağla
        services.AddBusinessServices(connectionString);

        // UI Formlarını kaydet
        services.AddTransient<MainRibbonForm>();

        var serviceProvider = services.BuildServiceProvider();

        // Veritabanı ilk başlatma ve tohumlama (Migration & Seed Data) kontrolü
        try
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            
            // Eğer LocalDB erişilebilir durumdaysa otomatik migrate ve seed et
            if (dbContext.Database.CanConnect())
            {
                dbContext.Database.Migrate();
                DataSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
            }
        }
        catch
        {
            // İlk açılışta LocalDB henüz başlatılmamışsa uygulamanın çökmesi engellenir
        }

        // Ana RibbonForm'u DI üzerinden başlat
        var mainForm = serviceProvider.GetRequiredService<MainRibbonForm>();
        Application.Run(mainForm);
    }
}
