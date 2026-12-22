using System.Text.Json;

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

/// <summary>Asistan sorgularının sınıflandırıldığı güvenli kategoriler.</summary>
public enum AssistantFunctionCategory
{
    Personnel,
    AttendanceAndPayroll,
    Tasks,
    Stock,
    Procurement,
    Subcontractors,
    SiteAndReports
}

/// <summary>Kullanıcıya gösterilen kategori ve örnek soru bilgisi.</summary>
public sealed record AssistantFunctionCategoryInfo(
    AssistantFunctionCategory Category,
    string Name,
    string Description,
    IReadOnlyList<string> ExampleQuestions);

/// <summary>Yönlendiricide AI modeline gösterilen whitelist fonksiyon tanımı.</summary>
public sealed record AssistantFunctionDescriptor(
    string Name,
    AssistantFunctionCategory Category,
    string Description,
    string ParametersSchema);

/// <summary>Bir AI fonksiyonu için doğrulanmış JSON parametreleri.</summary>
public sealed record AssistantFunctionCall(string Name, JsonElement Parameters);

/// <summary>Tipli parametre ve sonuç DTO'su kullanan salt okunur whitelist sorgusu.</summary>
public interface IAssistantFunction
{
    string Name { get; }
    AssistantFunctionCategory Category { get; }
    string Description { get; }
    string ParametersSchema { get; }
    Task<object> ExecuteAsync(int projectId, JsonElement parameters, CancellationToken cancellationToken = default);
}

/// <summary>Kategorilere göre whitelist fonksiyonlarını bulur ve çalıştırır.</summary>
public interface IAssistantFunctionRegistry
{
    IReadOnlyList<AssistantFunctionCategoryInfo> Categories { get; }
    IReadOnlyList<AssistantFunctionDescriptor> GetFunctions(IReadOnlyCollection<AssistantFunctionCategory> categories);
    Task<object> ExecuteAsync(string functionName, int projectId, JsonElement parameters, CancellationToken cancellationToken = default);
}

/// <summary>AI sorgusu parametre doğrulamasındaki Türkçe kullanıcı hatası.</summary>
public sealed class AssistantFunctionValidationException : Exception
{
    /// <summary>Doğrulama hatasını oluşturur.</summary>
    public AssistantFunctionValidationException(string message) : base(message) { }
}

/// <summary>Şantiye kapsamındaki bir sohbet turunun saklanmış metinleri.</summary>
public sealed record AiChatLogMessage(string Prompt, string Response);

/// <summary>
/// Gizlilik filtresinden geçmiş AI sohbetlerini saklama sözleşmesi.
/// </summary>
public interface IAiChatLogStore
{
    /// <summary>Maskeleme uygulanmış AI sohbetini kaydeder.</summary>
    Task SaveAsync(int? userId, string prompt, string response, CancellationToken cancellationToken = default);
    /// <summary>Belirtilen şantiye kapsamında maskeleme uygulanmış sohbeti kaydeder.</summary>
    Task SaveForProjectAsync(int? userId, int projectId, string prompt, string response, CancellationToken cancellationToken = default);
    /// <summary>Şantiye ve kullanıcı kapsamındaki en yeni sohbet turlarını döner.</summary>
    Task<IReadOnlyList<AiChatLogMessage>> GetRecentAsync(int? userId, int projectId, int count = 6, CancellationToken cancellationToken = default);
}
