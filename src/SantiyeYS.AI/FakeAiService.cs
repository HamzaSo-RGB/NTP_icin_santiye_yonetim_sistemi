using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.AI;

/// <summary>
/// API anahtarı olmadan kullanılabilen örnek yanıt sağlayıcısı.
/// </summary>
public sealed class FakeAiService : IAiService
{
    private readonly IAiReadOnlyDataProvider _dataProvider;
    private readonly IAiChatLogStore _logStore;
    private readonly Func<int?> _userIdAccessor;

    public FakeAiService(IAiReadOnlyDataProvider dataProvider, IAiChatLogStore logStore, Func<int?> userIdAccessor)
    {
        _dataProvider = dataProvider ?? throw new ArgumentNullException(nameof(dataProvider));
        _logStore = logStore ?? throw new ArgumentNullException(nameof(logStore));
        _userIdAccessor = userIdAccessor ?? throw new ArgumentNullException(nameof(userIdAccessor));
    }

    /// <inheritdoc />
    public Task<string> CreateDailyReportDraftAsync(string fieldNotes, CancellationToken cancellationToken = default)
    {
        string notes = AiPrivacyFilter.Redact(fieldNotes).Trim();
        if (string.IsNullOrWhiteSpace(notes)) return Task.FromResult("Taslak oluşturmak için saha notu giriniz.");
        return Task.FromResult($"Saha çalışmaları kapsamında {notes.TrimEnd('.', ' ')} gerçekleştirilmiştir. Çalışmalar günlük iş programı ve iş sağlığı güvenliği kurallarına uygun şekilde yürütülmüştür.");
    }

    /// <inheritdoc />
    public Task<string> AnalyzeTaskRiskAsync(string title, DateTime startDate, DateTime endDate, int progressPercentage, CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        string risk = endDate.Date < today && progressPercentage < 100
            ? "Görev planlanan bitiş tarihini aşmıştır ve tamamlanma oranı %100 değildir. Gecikme riski yüksektir; kaynak ve bağımlılıkları gözden geçiriniz."
            : endDate.Date <= today.AddDays(7) && progressPercentage < 80
                ? "Görev bitiş tarihine yaklaşırken ilerleme seviyesi düşük görünüyor. Gecikme riskini azaltmak için günlük ilerlemeyi ve olası engelleri takip ediniz."
                : "Mevcut ilerleme ve tarih bilgilerine göre belirgin bir gecikme riski görünmüyor. Planlanan takibi sürdürünüz.";
        return Task.FromResult($"Örnek AI yorumu — {AiPrivacyFilter.Redact(title)}: {risk}");
    }

    /// <inheritdoc />
    public async Task<string> ChatAsync(string question, int projectId, CancellationToken cancellationToken = default)
    {
        string cleanQuestion = AiPrivacyFilter.Redact(question).Trim();
        var summaryTask = SelectSafeSummaryAsync(cleanQuestion, projectId, cancellationToken);
        string answer = await summaryTask;
        answer = AiPrivacyFilter.Redact(answer);
        await _logStore.SaveAsync(_userIdAccessor(), cleanQuestion, answer, cancellationToken);
        return answer;
    }

    private Task<string> SelectSafeSummaryAsync(string question, int projectId, CancellationToken cancellationToken)
    {
        if (ContainsAny(question, "stok", "malzeme", "kritik")) return _dataProvider.GetCriticalStockSummaryAsync(projectId, cancellationToken);
        if (ContainsAny(question, "geciken", "gecikme", "görev", "gorev")) return _dataProvider.GetOverdueTaskSummaryAsync(projectId, cancellationToken);
        if (ContainsAny(question, "hakediş", "hakedis", "ödeme", "odeme")) return _dataProvider.GetMonthlyProgressPaymentSummaryAsync(projectId, cancellationToken);
        if (ContainsAny(question, "sipariş", "siparis", "açık sipariş", "acik siparis")) return _dataProvider.GetOpenPurchaseOrderSummaryAsync(projectId, cancellationToken);
        if (ContainsAny(question, "personel", "çalışan", "calisan", "aktif çalışan")) return _dataProvider.GetActiveEmployeeCountSummaryAsync(projectId, cancellationToken);
        return Task.FromResult("Bu soru için tanımlı güvenli veri fonksiyonlarından uygun olanı belirleyemedim. Kritik stok, geciken görevler, bu ay hakediş, açık siparişler veya aktif personel hakkında soru sorabilirsiniz.");
    }

    private static bool ContainsAny(string value, params string[] terms) => terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
