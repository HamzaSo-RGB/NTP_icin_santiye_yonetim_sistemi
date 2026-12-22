namespace SantiyeYS.Core.Interfaces;

/// <summary>
/// AI istekleri için kişisel veri içermeyen, salt okunur özetleri sağlar.
/// </summary>
public interface IAiReadOnlyDataProvider
{
    /// <summary>Kritik stok seviyelerini özetler.</summary>
    Task<string> GetCriticalStockSummaryAsync(int projectId, CancellationToken cancellationToken = default);
    /// <summary>Geciken görevleri özetler.</summary>
    Task<string> GetOverdueTaskSummaryAsync(int projectId, CancellationToken cancellationToken = default);
    /// <summary>Bu ayın hakediş toplamını özetler.</summary>
    Task<string> GetMonthlyProgressPaymentSummaryAsync(int projectId, CancellationToken cancellationToken = default);
    /// <summary>Açık siparişleri özetler.</summary>
    Task<string> GetOpenPurchaseOrderSummaryAsync(int projectId, CancellationToken cancellationToken = default);
    /// <summary>Aktif personel sayısını döner.</summary>
    Task<string> GetActiveEmployeeCountSummaryAsync(int projectId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Gizlilik filtresinden geçmiş AI sohbetlerini saklama sözleşmesi.
/// </summary>
public interface IAiChatLogStore
{
    /// <summary>Maskeleme uygulanmış AI sohbetini kaydeder.</summary>
    Task SaveAsync(int? userId, string prompt, string response, CancellationToken cancellationToken = default);
}
