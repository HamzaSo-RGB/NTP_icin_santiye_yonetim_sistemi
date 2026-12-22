using System.Text.RegularExpressions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// AI istekleri için kişisel veri içermeyen, salt okunur özetleri sağlar.
/// </summary>
public sealed class AiReadOnlyDataProvider : IAiReadOnlyDataProvider
{
    private readonly IStockService _stockService;
    private readonly ITaskService _taskService;
    private readonly IPurchaseOrderService _purchaseOrderService;
    private readonly IEmployeeService _employeeService;
    private readonly IUnitOfWork _unitOfWork;

    public AiReadOnlyDataProvider(IStockService stockService, ITaskService taskService, IPurchaseOrderService purchaseOrderService, IEmployeeService employeeService, IUnitOfWork unitOfWork)
    {
        _stockService = stockService ?? throw new ArgumentNullException(nameof(stockService));
        _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        _purchaseOrderService = purchaseOrderService ?? throw new ArgumentNullException(nameof(purchaseOrderService));
        _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <inheritdoc />
    public async Task<string> GetCriticalStockSummaryAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var balances = await _stockService.GetStockBalancesAsync(projectId, cancellationToken);
        var critical = balances.Where(balance => balance.CurrentStock < balance.MinimumStockLevel).ToList();
        if (critical.Count == 0) return "Kritik seviyenin altında stok bulunmuyor.";
        return $"Kritik stok kalemi/depo sayısı: {critical.Count}. Toplam mevcut miktar: {critical.Sum(item => item.CurrentStock):N2}; kritik ürünler: {string.Join(", ", critical.Select(item => item.MaterialName).Distinct().Take(8))}.";
    }

    /// <inheritdoc />
    public async Task<string> GetOverdueTaskSummaryAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var tasks = await _taskService.GetTasksByProjectAsync(projectId, cancellationToken);
        var overdue = tasks.Where(task => task.DelayDays > 0 && task.ProgressPercentage < 100).ToList();
        if (overdue.Count == 0) return "Tamamlanmamış gecikmiş görev bulunmuyor.";
        return $"Tamamlanmamış gecikmiş görev sayısı: {overdue.Count}. En yüksek gecikme: {overdue.Max(task => task.DelayDays)} gün. Ortalama ilerleme: %{overdue.Average(task => task.ProgressPercentage):N0}.";
    }

    /// <inheritdoc />
    public async Task<string> GetMonthlyProgressPaymentSummaryAsync(int projectId, CancellationToken cancellationToken = default)
    {
        DateTime start = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime end = start.AddMonths(1);
        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            payment => payment.ProjectId == projectId && payment.CreatedAt >= start && payment.CreatedAt < end,
            null,
            cancellationToken);
        return $"Bu ay oluşturulan hakediş sayısı: {payments.Count}. Brüt toplam: {payments.Sum(payment => payment.GrossAmount):N2} TL; net toplam: {payments.Sum(payment => payment.NetAmount):N2} TL.";
    }

    /// <inheritdoc />
    public async Task<string> GetOpenPurchaseOrderSummaryAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var orders = await _purchaseOrderService.GetOrdersAsync(projectId, cancellationToken);
        var open = orders.Where(order => order.Status is PurchaseOrderStatus.Taslak or PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim).ToList();
        return $"Açık veya kısmen teslim edilmiş sipariş sayısı: {open.Count}. Sipariş tutarı toplamı: {open.Sum(order => order.TotalAmount):N2} TL.";
    }

    /// <inheritdoc />
    public async Task<string> GetActiveEmployeeCountSummaryAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var employees = await _employeeService.GetAllEmployeesAsync(projectId, cancellationToken: cancellationToken);
        return $"Aktif personel sayısı: {employees.Count(employee => employee.IsActive)}.";
    }
}

/// <summary>
/// Kullanıcı ve AI sohbet özetlerini AiChatLog tablosuna kaydeder.
/// </summary>
public sealed partial class AiChatLogStore : IAiChatLogStore
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;

    public AiChatLogStore(IUnitOfWork unitOfWork, ISessionContext sessionContext)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
    }

    /// <inheritdoc />
    public async Task SaveAsync(int? userId, string prompt, string response, CancellationToken cancellationToken = default)
    {
        await SaveForProjectAsync(userId, _sessionContext.ActiveProjectId, prompt, response, cancellationToken);
    }

    public async Task SaveForProjectAsync(int? userId, int projectId, string prompt, string response, CancellationToken cancellationToken = default)
    {
        await SaveForProjectAsync(userId, (int?)projectId, prompt, response, cancellationToken);
    }

    private async Task SaveForProjectAsync(int? userId, int? projectId, string prompt, string response, CancellationToken cancellationToken)
    {
        await _unitOfWork.Repository<AiChatLog>().AddAsync(new AiChatLog
        {
            UserId = userId ?? _sessionContext.CurrentUser?.Id,
            ProjectId = projectId,
            Prompt = RedactPersonalData(prompt),
            Response = RedactPersonalData(response),
            Sentiment = "Nötr"
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AiChatLogMessage>> GetRecentAsync(int? userId, int projectId, int count = 6, CancellationToken cancellationToken = default)
    {
        if (userId is not int id) return Array.Empty<AiChatLogMessage>();
        int take = Math.Clamp(count, 1, 6);
        var logs = await _unitOfWork.Repository<AiChatLog>().GetAsync(
            log => log.UserId == id && log.ProjectId == projectId,
            query => query.OrderByDescending(log => log.CreatedAt),
            cancellationToken);
        return logs.Take(take).Reverse().Select(log => new AiChatLogMessage(log.Prompt, log.Response)).ToList();
    }

    private static string RedactPersonalData(string value) => IdentityNumberRegex().Replace(PhoneNumberRegex().Replace(value, "[kişisel veri]"), "[kişisel veri]");

    [GeneratedRegex("(?<!\\d)(?:\\+?90|0)?5\\d{9}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberRegex();

    [GeneratedRegex("(?<!\\d)\\d{11}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex IdentityNumberRegex();
}
