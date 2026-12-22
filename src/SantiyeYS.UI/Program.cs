using DevExpress.LookAndFeel;
using DevExpress.Skins;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.AI;
using SantiyeYS.Business;
using SantiyeYS.Core.Interfaces;
using SantiyeYS.Business.Services;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Seed;
using SantiyeYS.UI.Controls;
using SantiyeYS.UI.Forms;
using SantiyeYS.UI.Helpers;
using SantiyeYS.UI.Services;

namespace SantiyeYS.UI;

internal class Program
{
    /// <summary>
    /// Uygulamanın ana giriş noktası.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Merkezi hata yönetimi yakalayıcıları
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) => ExceptionHandler.Handle(args.Exception, "UI Thread Exception");
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                ExceptionHandler.Handle(ex, "AppDomain Unhandled Exception");
            }
        };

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
        var aiConfigurationBuilder = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory);
        if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
        {
            aiConfigurationBuilder.AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true);
        }
        var aiConfiguration = aiConfigurationBuilder.AddUserSecrets<Program>(optional: true).Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\mssqllocaldb;Database=SantiyeYS_Db;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        // Dependency Injection (DI) Konteynerini kur
        var services = new ServiceCollection();
        services.AddBusinessServices(connectionString);
        services.AddScoped<IAiReadOnlyDataProvider, AiReadOnlyDataProvider>();
        services.AddScoped<IAiChatLogStore, AiChatLogStore>();
        services.AddScoped<Func<int?>>(provider => () => provider.GetRequiredService<ISessionContext>().CurrentUser?.Id);
        services.AddScoped<IReportExporter, PdfReportExporter>();
        services.AddScoped<IReportExporter, ExcelReportExporter>();
        services.AddAiServices(aiConfiguration);

        // UI Formları ve Modül Kontrolleri
        services.AddTransient<LoginForm>();
        services.AddTransient<MainRibbonForm>();
        services.AddTransient<ProjectListControl>();
        services.AddTransient<TaskModuleControl>();
        services.AddTransient<DailyReportModuleControl>();
        services.AddTransient<AiAssistantModuleControl>();
        services.AddTransient<DashboardModuleControl>();
        services.AddTransient<EmployeeListControl>();
        services.AddTransient<AttendanceModuleControl>();
        services.AddTransient<AdvanceControl>();
        services.AddTransient<PayrollSummaryControl>();
        services.AddTransient<SubcontractorModuleControl>();
        services.AddTransient<ContractModuleControl>();
        services.AddTransient<ProgressPaymentModuleControl>();
        services.AddTransient<MaterialModuleControl>();
        services.AddTransient<WarehouseModuleControl>();
        services.AddTransient<StockModuleControl>();
        services.AddTransient<PurchaseRequestModuleControl>();
        services.AddTransient<PurchaseOrderModuleControl>();

        var serviceProvider = services.BuildServiceProvider();

        // Veritabanı ilk başlatma ve tohumlama (Migration & Seed Data) kontrolü
        try
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.Database.Migrate();
            DataSeeder.SeedAsync(dbContext).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            ExceptionHandler.LogException(ex, "Veritabanı başlangıç migration/seed hatası");

            if (ExceptionHandler.IsDatabaseConnectionException(ex))
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    "Veritabanına bağlanılamadı. Lütfen SQL Server LocalDB servisinin çalıştığından ve bağlantı ayarlarının doğru olduğundan emin olunuz.",
                    "Veritabanı Bağlantı Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            else
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    "Başlangıç verileri yüklenirken hata oluştu, ayrıntı log dosyasında.",
                    "Başlangıç Verisi Hatası",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return;
        }

        // Giriş ve Ana Pencere döngüsü (Çıkış yapıldığında tekrar giriş ekranı açılır)
        while (true)
        {
            using var loginScope = serviceProvider.CreateScope();
            var loginForm = loginScope.ServiceProvider.GetRequiredService<LoginForm>();
            if (loginForm.ShowDialog() != DialogResult.OK)
            {
                break;
            }

            using var mainScope = serviceProvider.CreateScope();
            var mainForm = mainScope.ServiceProvider.GetRequiredService<MainRibbonForm>();
            Application.Run(mainForm);

            if (!mainForm.IsLogoutRequested)
            {
                break;
            }
        }
    }
}
