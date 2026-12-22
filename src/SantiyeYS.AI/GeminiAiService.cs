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
    private readonly IAssistantFunctionRegistry _functionRegistry;
    private readonly IAiChatLogStore _logStore;
    private readonly Func<int?> _userIdAccessor;

    public GeminiAiService(HttpClient httpClient, IConfiguration configuration, IAssistantFunctionRegistry functionRegistry, IAiChatLogStore logStore, Func<int?> userIdAccessor)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentNullException.ThrowIfNull(configuration);
        _apiKey = configuration["AiSettings:ApiKey"] ?? string.Empty;
        _model = configuration["AiSettings:Model"] ?? "gemini-2.5-flash";
        _baseUrl = configuration["AiSettings:BaseUrl"] ?? "https://generativelanguage.googleapis.com/v1beta";
        _functionRegistry = functionRegistry ?? throw new ArgumentNullException(nameof(functionRegistry));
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
        if (projectId <= 0) return "Asistanı kullanmak için geçerli bir aktif şantiye seçiniz.";

        int? userId = _userIdAccessor();
        var history = await _logStore.GetRecentAsync(userId, projectId, 3, cancellationToken);
        string context = history.Count == 0 ? "Önceki sohbet geçmişi yok." : "Son 6 mesaj:\n" +
            string.Join("\n", history.Select(m => $"Kullanıcı: {AiPrivacyFilter.Redact(m.Prompt)}\nAsistan: {AiPrivacyFilter.Redact(m.Response)}"));
        var categoryList = JsonSerializer.Serialize(_functionRegistry.Categories.Select(c => new { key = c.Category.ToString(), c.Name, c.Description }));
        var (categoryText, categoryError) = await GenerateAsync(
            $"Soruyu yalnızca şu kategorilerden sınıflandır; başka araç veya fonksiyon üretme. Yalnız JSON {{\"categories\":[\"CategoryKey\"]}} döndür; eşleşme yoksa boş dizi kullan. Kategoriler: {categoryList}\n{context}\nSoru: {safeQuestion}", cancellationToken);
        string answer;
        if (categoryError != null)
        {
            answer = categoryError;
        }
        else if (!TryParseCategories(categoryText!, out var selectedCategories))
        {
            answer = "Soru için güvenli bir sorgu eşleştiremedim; şantiye verisine erişimim yok.";
        }
        else if (selectedCategories.Count == 0)
        {
            answer = await AnswerWithoutSiteDataAsync(safeQuestion, context, cancellationToken);
        }
        else
        {
            var functions = _functionRegistry.GetFunctions(selectedCategories);
            string functionList = JsonSerializer.Serialize(functions.Select(f => new { f.Name, Category = f.Category.ToString(), f.Description, f.ParametersSchema }));
            var (callsText, callsError) = await GenerateAsync(
                $"Yalnız aşağıdaki whitelist fonksiyonlarını seç; birden fazla olabilir, en fazla 5 tane. Ham SQL üretme. Yalnız JSON {{\"calls\":[{{\"name\":\"exact.name\",\"parameters\":{{}}}}]}} döndür; eşleşme yoksa boş dizi kullan. Fonksiyonlar: {functionList}\n{context}\nSoru: {safeQuestion}", cancellationToken);
            if (callsError != null)
            {
                answer = callsError;
            }
            else if (!TryParseCalls(callsText!, functions, out var calls) || calls.Count == 0)
            {
                answer = await AnswerWithoutSiteDataAsync(safeQuestion, context, cancellationToken);
            }
            else
            {
                var results = new List<object>();
                string? validationMessage = null;
                foreach (var call in calls)
                {
                    try
                    {
                        results.Add(await _functionRegistry.ExecuteAsync(call.Name, projectId, call.Parameters, cancellationToken));
                    }
                    catch (AssistantFunctionValidationException ex)
                    {
                        validationMessage = ex.Message;
                        break;
                    }
                }
                if (validationMessage != null)
                {
                    answer = validationMessage;
                }
                else
                {
                    string data = AiPrivacyFilter.Redact(JsonSerializer.Serialize(results));
                    var (response, responseError) = await GenerateAsync(
                        $"Yalnız verilen sorgu sonuçlarını kullanarak Türkçe yanıtla ve sonuçları birleştir. Veri dışı çıkarım yapma; T.C. no, telefon, adres veya IBAN verme. Soru: {safeQuestion}\n{context}\nSorgu sonuçları: {data}", cancellationToken);
                    answer = response ?? responseError!;
                }
            }
        }

        answer = AiPrivacyFilter.Redact(answer);
        await _logStore.SaveForProjectAsync(userId, projectId, safeQuestion, answer, cancellationToken);
        return answer;
    }

    /// <inheritdoc />
    public IReadOnlyList<AssistantFunctionCategoryInfo> GetAssistantCategories() => _functionRegistry.Categories;

    private async Task<string> AnswerWithoutSiteDataAsync(string question, string context, CancellationToken cancellationToken)
    {
        var (response, error) = await GenerateAsync(
            $"Genel bilgi sorularını Türkçe yanıtla. Şantiye veya proje verisi sorulursa açıkça 'Bu veriye erişimim yok.' de; şantiye verisi uydurma ve eski sohbeti güncel veri gibi sunma. Soru: {question}\n{context}", cancellationToken);
        return response ?? error!;
    }

    private static bool TryParseCategories(string json, out IReadOnlyList<AssistantFunctionCategory> categories)
    {
        categories = Array.Empty<AssistantFunctionCategory>();
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("categories", out var array) || array.ValueKind != JsonValueKind.Array) return false;
            var selected = array.EnumerateArray()
                .Where(x => x.ValueKind == JsonValueKind.String)
                .Select(x => Enum.TryParse(x.GetString(), true, out AssistantFunctionCategory category) && Enum.IsDefined(category) ? (AssistantFunctionCategory?)category : null)
                .Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
            categories = selected;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryParseCalls(string json, IReadOnlyList<AssistantFunctionDescriptor> allowedFunctions, out IReadOnlyList<AssistantFunctionCall> calls)
    {
        calls = Array.Empty<AssistantFunctionCall>();
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("calls", out var array) || array.ValueKind != JsonValueKind.Array) return false;
            var allowed = allowedFunctions.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var selected = new List<AssistantFunctionCall>();
            foreach (var item in array.EnumerateArray())
            {
                if (selected.Count >= 5) break;
                if (!item.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String) continue;
                string? name = nameElement.GetString();
                if (name == null || !allowed.Contains(name) || selected.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                JsonElement parameters = item.TryGetProperty("parameters", out var value) && value.ValueKind == JsonValueKind.Object
                    ? value.Clone()
                    : JsonSerializer.SerializeToElement(new { });
                selected.Add(new AssistantFunctionCall(name, parameters));
            }
            calls = selected;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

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
}
