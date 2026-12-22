using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Aktif şantiye dashboard metriklerini sağlayan sözleşme.
/// </summary>
public interface IDashboardService
{
    /// <summary>Seçilen şantiyenin KPI ve grafik verilerini döner.</summary>
    Task<DashboardDto> GetDashboardAsync(int projectId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Dashboard KPI ve grafik verilerini Business katmanında hesaplar.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStockService _stockService;
    private readonly IPurchaseOrderService _purchaseOrderService;

    public DashboardService(IUnitOfWork unitOfWork, IStockService stockService, IPurchaseOrderService purchaseOrderService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _purchaseOrderService = purchaseOrderService ?? throw new ArgumentNullException(nameof(purchaseOrderService));
    }

    /// <inheritdoc />
    public async Task<DashboardDto> GetDashboardAsync(int projectId, CancellationToken cancellationToken = default)
    {
        if (projectId <= 0) throw new BusinessException("Dashboard için geçerli bir şantiye seçiniz.", "DASHBOARD_PROJECT_REQUIRED");
        DateTime today = DateTime.Today;
        DateTime monthStart = new(today.Year, today.Month, 1);
        DateTime nextMonth = monthStart.AddMonths(1);
        DateTime chartStart = monthStart.AddMonths(-5);

        var employees = await _unitOfWork.Repository<Employee>().GetAsync(
            employee => employee.ProjectId == projectId && (!employee.TerminationDate.HasValue || employee.TerminationDate.Value.Date > today),
            null,
            cancellationToken);
        var attendances = await _unitOfWork.Repository<Attendance>().GetAsync(
            attendance => attendance.ProjectId == projectId && attendance.Date >= monthStart && attendance.Date < nextMonth,
            null,
            cancellationToken);
        var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(task => task.ProjectId == projectId, cancellationToken);
        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            payment => payment.ProjectId == projectId && payment.CreatedAt >= chartStart && payment.CreatedAt < nextMonth,
            null,
            cancellationToken);
        var stockBalances = await _stockService.GetStockBalancesAsync(projectId, cancellationToken);
        var orders = await _purchaseOrderService.GetOrdersAsync(projectId, cancellationToken);

        var monthly = Enumerable.Range(0, 6)
            .Select(offset => monthStart.AddMonths(offset - 5))
            .Select(month => new MonthlyProgressPaymentDto(
                month.ToString("MMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")),
                payments.Where(payment => payment.CreatedAt.Year == month.Year && payment.CreatedAt.Month == month.Month).Sum(payment => payment.GrossAmount)))
            .ToList();
        var currentPayments = payments.Where(payment => payment.CreatedAt >= monthStart && payment.CreatedAt < nextMonth);
        var openOrders = orders.Count(order => order.Status is PurchaseOrderStatus.Taslak or PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim);
        var taskStatuses = Enum.GetValues<ProjectTaskStatus>()
            .Select(status => new TaskStatusSliceDto(status.ToString(), tasks.Count(task => task.Status == status)))
            .ToList();

        return new DashboardDto(
            employees.Count,
            attendances.Count,
            tasks.Count(task => task.EndDate.Date < today && task.ProgressPercentage < 100),
            stockBalances.Where(balance => balance.CurrentStock < balance.MinimumStockLevel).Select(balance => balance.MaterialId).Distinct().Count(),
            openOrders,
            currentPayments.Sum(payment => payment.GrossAmount),
            taskStatuses,
            monthly);
    }
}
