using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.AI;

/// <summary>
/// Yapay zeka ile rapor taslağı, sohbet ve görev riski analizi sözleşmesi.
/// </summary>
public interface IAiService
{
    /// <summary>Kısa saha notlarından resmî rapor metni oluşturur.</summary>
    Task<string> CreateDailyReportDraftAsync(string fieldNotes, CancellationToken cancellationToken = default);
    /// <summary>Görev ilerlemesi ve tarihlerine göre kısa risk yorumu oluşturur.</summary>
    Task<string> AnalyzeTaskRiskAsync(string title, DateTime startDate, DateTime endDate, int progressPercentage, CancellationToken cancellationToken = default);
    /// <summary>Güvenli, salt okunur şantiye verilerini kullanarak soruyu yanıtlar.</summary>
    Task<string> ChatAsync(string question, int projectId, CancellationToken cancellationToken = default);
    /// <summary>Asistan ekranında gösterilen kategori ve örnek soruları döner.</summary>
    IReadOnlyList<AssistantFunctionCategoryInfo> GetAssistantCategories();
}
