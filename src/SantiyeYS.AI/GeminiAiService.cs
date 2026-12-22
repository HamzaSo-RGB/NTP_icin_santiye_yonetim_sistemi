using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.AI;

/// <summary>
/// Gemini REST API kullanan rapor, sohbet ve risk analizi sağlayıcısı.
/// </summary>
public sealed class GeminiAiService : IAiService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly string _baseUrl;
    private readonly IAiReadOnlyDataProvider _dataProvider;
    private readonly IAiChatLogStore _logStore;
    private readonly Func<int?> _userIdAccessor;

    public GeminiAiService(HttpClient httpClient, IConfiguration configuration, IAiReadOnlyDataProvider dataProvider, IAiChatLogStore logStore, Func<int?> userIdAccessor)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentNullException.ThrowIfNull(configuration);
        _apiKey = configuration["AiSettings:ApiKey"] ?? string.Empty;
        _model = configuration["AiSettings:Model"] ?? "gemini-2.5-flash";
        _baseUrl = configuration["AiSettings:BaseUrl"] ?? "https://generativelanguage.googleapis.com/v1beta";
        _dataProvider = dataProvider ?? throw new ArgumentNullException(nameof(dataProvider));
        _logStore = logStore ?? throw new ArgumentNullException(nameof(logStore));
        _userIdAccessor = userIdAccessor ?? throw new ArgumentNullException(nameof(userIdAccessor));
    }

    /// <inheritdoc />
    public async Task<string> CreateDailyReportDraftAsync(string fieldNotes, CancellationToken cancellationToken = default)
    {
        string notes = AiPrivacyFilter.Redact(fieldNotes).Trim();
        if (string.IsNullOrWhiteSpace(notes)) return "Taslak oluşturmak için saha notu giriniz.";
        var (text, error) = await GenerateAsync($"Kısa saha notlarını resmi, açık ve akıcı Türkçe günlük şantiye raporu metnine dönüştür. Yeni olgu ekleme. Yalnızca rapor metnini ver. Notlar: {notes}", cancellationToken);
        return text ?? error!;
    }

    /// <inheritdoc />
    public async Task<string> AnalyzeTaskRiskAsync(string title, DateTime startDate, DateTime endDate, int progressPercentage, CancellationToken cancellationToken = default)
    {
        string safeTitle = AiPrivacyFilter.Redact(title);
        string prompt = $"Türkçe ve en fazla iki cümleyle gecikme riskini yorumla. Yalnızca verilen görev adı, tarihler ve ilerlemeyi kullan; kesin hüküm verme. Görev: {safeTitle}; başlangıç: {startDate:yyyy-MM-dd}; bitiş: {endDate:yyyy-MM-dd}; ilerleme: %{progressPercentage}; bugün: {DateTime.Today:yyyy-MM-dd}.";
        var (text, error) = await GenerateAsync(prompt, cancellationToken);
        return text ?? error!;
    }

    /// <inheritdoc />
    public async Task<string> ChatAsync(string question, int projectId, CancellationToken cancellationToken = default)
    {
        string safeQuestion = AiPrivacyFilter.Redact(question).Trim();
        if (string.IsNullOrWhiteSpace(safeQuestion)) return "Lütfen bir soru yazınız.";
        const string functions = "CriticalStock, OverdueTasks, MonthlyProgressPayment, OpenPurchaseOrders, ActiveEmployees";
        var (selection, selectionError) = await GenerateAsync(
            $"Kullanıcının Türkçe sorusu için yalnızca uygun güvenli fonksiyon adını seç. Ham SQL üretme, başka metin yazma. Uygun değilse NONE döndür. İzinli adlar: {functions}. Soru: {safeQuestion}", cancellationToken);
        string answer;
        if (selectionError != null)
        {
            answer = selectionError;
        }
        else if (!TryParseFunction(selection!, out var function))
        {
            answer = "Bu soru için tanımlı güvenli veri fonksiyonlarından uygun olanı belirleyemedim. Kritik stok, geciken görevler, bu ay hakediş, açık siparişler veya aktif personel hakkında soru sorabilirsiniz.";
        }
        else
        {
            string summary = await GetSafeSummaryAsync(function, projectId, cancellationToken);
            var (response, responseError) = await GenerateAsync(
                $"Aşağıdaki özet verileri Türkçe ve kısa şekilde kullanarak kullanıcının sorusuna yanıt ver. Veri dışına çıkma ve kişisel veri çıkarımı yapma. Soru: {safeQuestion}\nGüvenli özet veri: {AiPrivacyFilter.Redact(summary)}", cancellationToken);
            answer = response ?? responseError!;
        }

        answer = AiPrivacyFilter.Redact(answer);
        await _logStore.SaveAsync(_userIdAccessor(), safeQuestion, answer, cancellationToken);
        return answer;
    }

    private async Task<string> GetSafeSummaryAsync(SafeAiFunction function, int projectId, CancellationToken cancellationToken) => function switch
    {
        SafeAiFunction.CriticalStock => await _dataProvider.GetCriticalStockSummaryAsync(projectId, cancellationToken),
        SafeAiFunction.OverdueTasks => await _dataProvider.GetOverdueTaskSummaryAsync(projectId, cancellationToken),
        SafeAiFunction.MonthlyProgressPayment => await _dataProvider.GetMonthlyProgressPaymentSummaryAsync(projectId, cancellationToken),
        SafeAiFunction.OpenPurchaseOrders => await _dataProvider.GetOpenPurchaseOrderSummaryAsync(projectId, cancellationToken),
        SafeAiFunction.ActiveEmployees => await _dataProvider.GetActiveEmployeeCountSummaryAsync(projectId, cancellationToken),
        _ => throw new InvalidOperationException("Tanınmayan güvenli AI fonksiyonu.")
    };

    private async Task<(string? Text, string? Error)> GenerateAsync(string prompt, CancellationToken cancellationToken)
    {
        var requestUri = $"{_baseUrl.TrimEnd('/')}/models/{Uri.EscapeDataString(_model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _apiKey);
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new { temperature = 0.2 }
        });
        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == (HttpStatusCode)429) return (null, "Yapay zeka kullanım kotası doldu. Lütfen daha sonra tekrar deneyiniz.");
            if (!response.IsSuccessStatusCode) return (null, $"Yapay zeka servisi yanıt vermedi (HTTP {(int)response.StatusCode}). Ayarları ve servis durumunu kontrol ediniz.");
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.GetArrayLength() > 0 &&
                parts[0].TryGetProperty("text", out var text))
            {
                return (text.GetString()?.Trim(), null);
            }
            return (null, "Yapay zeka geçerli bir yanıt üretemedi. Lütfen sorunuzu yeniden deneyiniz.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, "Yapay zeka isteği zaman aşımına uğradı. Lütfen daha sonra tekrar deneyiniz.");
        }
        catch (HttpRequestException)
        {
            return (null, "Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı ve API ayarlarını kontrol ediniz.");
        }
    }

    private static bool TryParseFunction(string value, out SafeAiFunction function)
    {
        string token = value.Trim().Trim('`', '"', '\'', '.', ':');
        return Enum.TryParse(token, ignoreCase: true, out function) && Enum.IsDefined(function);
    }

    private enum SafeAiFunction
    {
        CriticalStock,
        OverdueTasks,
        MonthlyProgressPayment,
        OpenPurchaseOrders,
        ActiveEmployees
    }
}
