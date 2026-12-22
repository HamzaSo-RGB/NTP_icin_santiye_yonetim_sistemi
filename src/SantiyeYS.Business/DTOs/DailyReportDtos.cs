namespace SantiyeYS.Business.DTOs;

/// <summary>
/// Günlük şantiye raporu ve fotoğraflarının görüntüleme modeli.
/// </summary>
public record DailyReportDto(
    int Id,
    int ProjectId,
    string ProjectName,
    DateTime ReportDate,
    string WeatherCondition,
    decimal Temperature,
    int TotalWorkersCount,
    string WorkDoneSummary,
    string? IssuesAndBlockers,
    string? SafetyNotes,
    string PreparedByName,
    IReadOnlyList<DailyReportPhotoDto> Photos);

/// <summary>
/// Günlük rapor fotoğrafı.
/// </summary>
public record DailyReportPhotoDto(int Id, string FilePath, string? Caption, DateTime TakenAt);

/// <summary>
/// Yeni günlük rapor oluşturma modeli.
/// </summary>
public record CreateDailyReportDto(
    int ProjectId,
    DateTime ReportDate,
    string WeatherCondition,
    decimal Temperature,
    int TotalWorkersCount,
    string WorkDoneSummary,
    string? IssuesAndBlockers,
    string? SafetyNotes,
    IReadOnlyList<string> PhotoFilePaths);

/// <summary>
/// Günlük rapor güncelleme modeli.
/// </summary>
public record UpdateDailyReportDto(
    int Id,
    DateTime ReportDate,
    string WeatherCondition,
    decimal Temperature,
    int TotalWorkersCount,
    string WorkDoneSummary,
    string? IssuesAndBlockers,
    string? SafetyNotes,
    IReadOnlyList<string> PhotoFilePaths);
