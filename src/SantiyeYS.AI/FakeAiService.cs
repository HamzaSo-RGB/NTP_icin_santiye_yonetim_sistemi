using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.AI;

/// <summary>
/// API anahtarı olmadan kullanılabilen örnek yanıt sağlayıcısı.
/// </summary>
public sealed class FakeAiService : IAiService
{
    private readonly IAssistantFunctionRegistry _functionRegistry;
    private readonly IAiChatLogStore _logStore;
    private readonly Func<int?> _userIdAccessor;

    public FakeAiService(IAssistantFunctionRegistry functionRegistry, IAiChatLogStore logStore, Func<int?> userIdAccessor)
    {
        _functionRegistry = functionRegistry ?? throw new ArgumentNullException(nameof(functionRegistry));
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
        if (string.IsNullOrWhiteSpace(cleanQuestion)) return "Lütfen bir soru yazınız.";
        if (projectId <= 0) return "Asistanı kullanmak için geçerli bir aktif şantiye seçiniz.";

        int? userId = _userIdAccessor();
        var history = await _logStore.GetRecentAsync(userId, projectId, 3, cancellationToken);
        string context = history.Count == 0 ? cleanQuestion : string.Join(" ", history.SelectMany(x => new[] { x.Prompt, x.Response }).Append(cleanQuestion));
        var categories = SelectCategories(context);
        string answer;
        if (categories.Count == 0)
        {
            answer = "Genel bilgi konusunda yardımcı olabilirim; şantiye verisi için bu veriye erişimim yok.";
        }
        else
        {
            var descriptors = _functionRegistry.GetFunctions(categories);
            var selected = descriptors.Select(d => SelectFunction(d.Category, context))
                .Where(name => name != null).Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var calls = descriptors.Where(d => selected.Contains(d.Name)).Take(5).ToList();
            if (calls.Count == 0)
            {
                answer = "Bu soru için uygun bir güvenli sorgu bulunamadı; şantiye verisine erişimim yok.";
            }
            else
            {
                var results = new List<object>();
                try
                {
                    foreach (var call in calls)
                    {
                        JsonElement parameters = CreateParameters(call.Name, context);
                        results.Add(await _functionRegistry.ExecuteAsync(call.Name, projectId, parameters, cancellationToken));
                    }
                    answer = "Örnek yanıt — " + string.Join(" ", results.Select(FormatResult));
                }
                catch (AssistantFunctionValidationException ex)
                {
                    answer = ex.Message;
                }
            }
        }

        answer = AiPrivacyFilter.Redact(answer);
        await _logStore.SaveForProjectAsync(userId, projectId, cleanQuestion, answer, cancellationToken);
        return answer;
    }

    /// <inheritdoc />
    public IReadOnlyList<AssistantFunctionCategoryInfo> GetAssistantCategories() => _functionRegistry.Categories;

    private static IReadOnlyList<AssistantFunctionCategory> SelectCategories(string question)
    {
        var selected = new List<AssistantFunctionCategory>();
        if (ContainsAny(question, "personel", "çalışan", "calisan", "puantaj", "izinli", "raporlu", "işe başlayan", "işten ayrılan")) selected.Add(AssistantFunctionCategory.Personnel);
        if (ContainsAny(question, "maaş", "maas", "brüt", "brut", "net ücret", "avans", "fazla mesai", "devamsızlık", "devamsizlik", "ücret", "ucret", "hakediş", "hakedis")) selected.Add(AssistantFunctionCategory.AttendanceAndPayroll);
        if (ContainsAny(question, "görev", "gorev", "gecik", "ilerleme", "iş programı")) selected.Add(AssistantFunctionCategory.Tasks);
        if (ContainsAny(question, "stok", "malzeme", "depo", "transfer", "tüketim", "tuketim")) selected.Add(AssistantFunctionCategory.Stock);
        if (ContainsAny(question, "satın alma", "satinalma", "talep", "sipariş", "siparis", "tedarikçi", "tedarikci")) selected.Add(AssistantFunctionCategory.Procurement);
        if (ContainsAny(question, "taşeron", "taseron", "sözleşme", "sozlesme", "hakediş", "hakedis")) selected.Add(AssistantFunctionCategory.Subcontractors);
        if (ContainsAny(question, "şantiye", "santiye", "rapor", "yağış", "yagis", "hava durumu", "bütçe", "butce")) selected.Add(AssistantFunctionCategory.SiteAndReports);
        return selected.Distinct().ToArray();
    }

    private static string? SelectFunction(AssistantFunctionCategory category, string question) => category switch
    {
        AssistantFunctionCategory.Personnel when ContainsAny(question, "izin", "raporlu", "mazeret") => "personnel.leave_and_sick_list",
        AssistantFunctionCategory.Personnel when ContainsAny(question, "puantaj", "bugün", "bugun", "geldi", "gelmedi") => "personnel.daily_attendance",
        AssistantFunctionCategory.Personnel when ContainsAny(question, "taşeron", "taseron") => "personnel.subcontractor_count",
        AssistantFunctionCategory.Personnel when ContainsAny(question, "başlayan", "başladı", "ayrılan", "işten") => "personnel.employee_changes",
        AssistantFunctionCategory.Personnel when ContainsAny(question, "çalışılan gün", "calisilan gun") => "personnel.monthly_work_summary",
        AssistantFunctionCategory.Personnel => "personnel.active_summary",
        AssistantFunctionCategory.AttendanceAndPayroll when ContainsAny(question, "avans") => "payroll.advance_totals",
        AssistantFunctionCategory.AttendanceAndPayroll when ContainsAny(question, "mesai") => "payroll.overtime_leaders",
        AssistantFunctionCategory.AttendanceAndPayroll when ContainsAny(question, "devamsızlık", "devamsizlik") => "payroll.absence_rate",
        AssistantFunctionCategory.AttendanceAndPayroll => "payroll.monthly_totals",
        AssistantFunctionCategory.Tasks when ContainsAny(question, "kritik") => "tasks.critical_delays",
        AssistantFunctionCategory.Tasks when ContainsAny(question, "hafta", "başlayan", "biten") => "tasks.this_week",
        AssistantFunctionCategory.Tasks when ContainsAny(question, "durumu", "adında", "adı") => "tasks.by_name",
        AssistantFunctionCategory.Tasks when ContainsAny(question, "gecik") => "tasks.overdue",
        AssistantFunctionCategory.Tasks => "tasks.progress_summary",
        AssistantFunctionCategory.Stock when ContainsAny(question, "kritik") => "stock.critical_materials",
        AssistantFunctionCategory.Stock when ContainsAny(question, "transfer") => "stock.transfer_history",
        AssistantFunctionCategory.Stock when ContainsAny(question, "tüket", "tuket") => "stock.top_consumption",
        AssistantFunctionCategory.Stock when ContainsAny(question, "depo", "değer", "deger") => "stock.warehouse_value",
        AssistantFunctionCategory.Stock when ContainsAny(question, "son hareket") => "stock.recent_movements",
        AssistantFunctionCategory.Stock when ContainsAny(question, "malzeme") => "stock.material_by_warehouse",
        AssistantFunctionCategory.Stock => "stock.critical_materials",
        AssistantFunctionCategory.Procurement when ContainsAny(question, "alışveriş", "alisveris", "siparişe dönmemiş") => "procurement.approved_not_ordered",
        AssistantFunctionCategory.Procurement when ContainsAny(question, "bekleyen", "onay") => "procurement.pending_requests",
        AssistantFunctionCategory.Procurement when ContainsAny(question, "tedarikçi", "tedarikci", "toplam") => "procurement.supplier_totals",
        AssistantFunctionCategory.Procurement when ContainsAny(question, "teslim alınan", "teslim alinan", "son sipariş") => "procurement.recent_received",
        AssistantFunctionCategory.Procurement => "procurement.open_orders",
        AssistantFunctionCategory.Subcontractors when ContainsAny(question, "bekleyen", "onay") => "subcontractors.pending_payments",
        AssistantFunctionCategory.Subcontractors when ContainsAny(question, "ilerleme", "yüzde", "yuzde") => "subcontractors.contract_progress",
        AssistantFunctionCategory.Subcontractors when ContainsAny(question, "hakediş", "hakedis", "ödenen", "odenen") => "subcontractors.payment_totals",
        AssistantFunctionCategory.Subcontractors => "subcontractors.contract_list",
        AssistantFunctionCategory.SiteAndReports when ContainsAny(question, "sorun", "engel") => "reports.issues_and_blockers",
        AssistantFunctionCategory.SiteAndReports when ContainsAny(question, "rapor", "özet", "ozet") && ContainsAny(question, "son", "günlük", "gunluk") => "reports.recent_summary",
        AssistantFunctionCategory.SiteAndReports when ContainsAny(question, "yağış", "yagis", "hava") => "reports.rainy_days",
        AssistantFunctionCategory.SiteAndReports when ContainsAny(question, "karşılaştır", "karsilastir", "tüm şantiyeler", "tum santiyeler") => "sites.comparison",
        AssistantFunctionCategory.SiteAndReports when ContainsAny(question, "rapor") => "reports.by_date",
        AssistantFunctionCategory.SiteAndReports => "sites.comparison",
        _ => null
    };

    private static JsonElement CreateParameters(string functionName, string question)
    {
        DateTime now = DateTime.Today;
        var dateMatch = Regex.Match(question, @"(?<!\d)(\d{4}-\d{2}-\d{2})(?!\d)");
        DateTime date = dateMatch.Success && DateTime.TryParseExact(dateMatch.Groups[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate) ? parsedDate : now;
        if (functionName is "personnel.daily_attendance" or "reports.by_date") return JsonSerializer.SerializeToElement(new { date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
        if (functionName is "personnel.leave_and_sick_list" or "personnel.employee_changes") return JsonSerializer.SerializeToElement(new { startDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), endDate = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
        if (functionName is "tasks.by_name") return JsonSerializer.SerializeToElement(new { name = ExtractTerm(question, "görev", "gorev") });
        if (functionName is "stock.material_by_warehouse") return JsonSerializer.SerializeToElement(new { materialName = ExtractTerm(question, "malzeme") });
        if (functionName is "personnel.subcontractor_count") return JsonSerializer.SerializeToElement(new { subcontractorName = ExtractTerm(question, "taşeron", "taseron") });
        if (functionName is "sites.comparison") return JsonSerializer.SerializeToElement(new { allProjects = ContainsAny(question, "tüm şantiyeler", "tum santiyeler", "bütün şantiyeler", "butun santiyeler") });
        var datedMonth = Regex.Match(question, @"(?<!\d)(20\d{2})[-/.](0?[1-9]|1[0-2])(?!\d)");
        if (datedMonth.Success) return JsonSerializer.SerializeToElement(new { month = int.Parse(datedMonth.Groups[2].Value, CultureInfo.InvariantCulture), year = int.Parse(datedMonth.Groups[1].Value, CultureInfo.InvariantCulture) });
        var monthMatch = Regex.Match(question, @"\b(1[0-2]|0?[1-9])\s*(?:ayında|ayi|ay)?\s*(20\d{2})?\b");
        int month = monthMatch.Success ? int.Parse(monthMatch.Groups[1].Value, CultureInfo.InvariantCulture) : now.Month;
        int year = monthMatch.Groups[2].Success ? int.Parse(monthMatch.Groups[2].Value, CultureInfo.InvariantCulture) : now.Year;
        return JsonSerializer.SerializeToElement(new { month, year });
    }

    private static string ExtractTerm(string question, params string[] triggers)
    {
        var quoted = Regex.Match(question, "[\\\"']([^\\\"']{2,80})[\\\"']");
        if (quoted.Success) return quoted.Groups[1].Value.Trim();
        foreach (string trigger in triggers)
        {
            int index = question.IndexOf(trigger, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                string term = question[(index + trigger.Length)..].Trim(' ', ':', '-', '"', '\'', '?', '.');
                int stop = term.IndexOfAny(new[] { ',', '?', '.' });
                if (stop >= 0) term = term[..stop];
                term = Regex.Replace(term, @"\b(için|icin|durumu|adında|adiyla|depo|hakkında|hakkinda)\b.*$", string.Empty, RegexOptions.IgnoreCase).Trim();
                if (term.Length is >= 2 and <= 80) return term;
            }
        }
        return triggers.Contains("malzeme") ? "Beton" : triggers.Contains("görev") || triggers.Contains("gorev") ? "Görev" : "Taşeron";
    }

    private static string FormatResult(object result)
    {
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(result));
        var root = document.RootElement;
        string summary = root.TryGetProperty("Summary", out var summaryProperty) ? summaryProperty.GetString() ?? string.Empty : string.Empty;
        var rows = new List<string>();
        if (root.TryGetProperty("Rows", out var rowsElement) && rowsElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in rowsElement.EnumerateArray().Take(12))
            {
                string fields = string.Join("; ", row.EnumerateObject().Where(x => x.Value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
                    .Select(x => $"{x.Name}: {x.Value}"));
                if (!string.IsNullOrWhiteSpace(fields)) rows.Add(fields);
            }
        }
        return summary + (rows.Count == 0 ? string.Empty : " " + string.Join(" | ", rows));
    }

    private static bool ContainsAny(string value, params string[] terms) => terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
}
