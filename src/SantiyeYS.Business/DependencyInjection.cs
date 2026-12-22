using Microsoft.Extensions.DependencyInjection;
using SantiyeYS.Business.Services;
using SantiyeYS.Core.Interfaces;
using SantiyeYS.Data;

namespace SantiyeYS.Business;

/// <summary>
/// İş mantığı (Business) ve Veri (Data) servislerini kapsayan DI uzantı metotları.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Katmanlı mimariye uygun olarak Data katmanını ve Business servislerini DI konteynerine bağlar.
    /// </summary>
    public static IServiceCollection AddBusinessServices(this IServiceCollection services, string connectionString)
    {
        // Data katmanı servislerini kaydet (DbContext, Repositories, UnitOfWork)
        services.AddDataServices(connectionString);

        // Oturum ve yetkilendirme servislerini singleton olarak kaydet
        services.AddSingleton<ISessionContext, AppSession>();
        services.AddSingleton<IAuthorizationService, AuthorizationService>();

        // Business servislerini kaydet
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IDailyReportService, DailyReportService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IAdvanceService, AdvanceService>();
        services.AddScoped<IPayrollService, PayrollService>();
        services.AddScoped<IPayrollCalculator, DailyWagePayrollCalculator>();
        services.AddScoped<ISubcontractorService, SubcontractorService>();
        services.AddScoped<IContractService, ContractService>();
        services.AddScoped<IProgressPaymentService, ProgressPaymentService>();
        services.AddScoped<IDeductionRule, RetentionDeductionRule>();
        services.AddScoped<IDeductionRule, AdvanceDeductionRule>();
        services.AddScoped<IDeductionRule, StampTaxDeductionRule>();
        services.AddScoped<IDeductionRule, WithholdingTaxDeductionRule>();
        services.AddScoped<IMaterialService, MaterialService>();
        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchaseRequestService, PurchaseRequestService>();
        services.AddScoped<IPurchaseOrderService, PurchaseOrderService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportDataService, ReportDataService>();
        services.AddScoped<IAssistantFunctionRegistry, AssistantFunctionRegistry>();

        return services;
    }
}
