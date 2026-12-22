using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Günlük şantiye raporlarını yönetir.
/// </summary>
public interface IDailyReportService
{
    /// <summary>Şantiyenin günlük raporlarını listeler.</summary>
    Task<IReadOnlyList<DailyReportDto>> GetReportsAsync(int projectId, CancellationToken cancellationToken = default);
    /// <summary>Yeni günlük rapor oluşturur.</summary>
    Task<DailyReportDto> CreateReportAsync(CreateDailyReportDto dto, CancellationToken cancellationToken = default);
    /// <summary>Günlük raporu günceller ve fotoğraflarını ekler.</summary>
    Task<DailyReportDto> UpdateReportAsync(UpdateDailyReportDto dto, CancellationToken cancellationToken = default);
    /// <summary>Günlük raporu mantıksal olarak siler.</summary>
    Task DeleteReportAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Günlük rapor iş kuralları, yetkilendirme ve fotoğraf depolamasını uygular.
/// </summary>
public sealed class DailyReportService : IDailyReportService
{
    private const long MaximumPhotoSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public DailyReportService(IUnitOfWork unitOfWork, ISessionContext sessionContext, IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DailyReportDto>> GetReportsAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(
            report => report.ProjectId == projectId,
            query => query.OrderByDescending(report => report.ReportDate),
            cancellationToken,
            report => report.Project,
            report => report.PreparedByUser,
            report => report.Photos);
        return reports.Select(MapToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<DailyReportDto> CreateReportAsync(CreateDailyReportDto dto, CancellationToken cancellationToken = default)
    {
        EnsureWritePermission();
        Validate(dto.ProjectId, dto.ReportDate, dto.WeatherCondition, dto.TotalWorkersCount, dto.WorkDoneSummary, dto.PhotoFilePaths);
        var user = _sessionContext.CurrentUser
            ?? throw new BusinessException("Günlük rapor oluşturmak için oturum açınız.", "AUTH_REQUIRED");
        await EnsureUniqueDateAsync(dto.ProjectId, dto.ReportDate, null, cancellationToken);
        await EnsureProjectExistsAsync(dto.ProjectId, cancellationToken);

        var report = new DailyReport
        {
            ProjectId = dto.ProjectId,
            ReportDate = dto.ReportDate.Date,
            WeatherCondition = dto.WeatherCondition.Trim(),
            Temperature = dto.Temperature,
            TotalWorkersCount = dto.TotalWorkersCount,
            WorkDoneSummary = dto.WorkDoneSummary.Trim(),
            IssuesAndBlockers = Normalize(dto.IssuesAndBlockers),
            SafetyNotes = Normalize(dto.SafetyNotes),
            PreparedByUserId = user.Id
        };
        await _unitOfWork.Repository<DailyReport>().AddAsync(report, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await AddPhotosAsync(report, dto.PhotoFilePaths, cancellationToken);
        return await GetReportAsync(report.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DailyReportDto> UpdateReportAsync(UpdateDailyReportDto dto, CancellationToken cancellationToken = default)
    {
        EnsureWritePermission();
        var report = await GetReportEntityAsync(dto.Id, cancellationToken)
            ?? throw new BusinessException("Günlük rapor bulunamadı.", "DAILY_REPORT_NOT_FOUND");
        Validate(report.ProjectId, dto.ReportDate, dto.WeatherCondition, dto.TotalWorkersCount, dto.WorkDoneSummary, dto.PhotoFilePaths);
        await EnsureUniqueDateAsync(report.ProjectId, dto.ReportDate, report.Id, cancellationToken);

        report.ReportDate = dto.ReportDate.Date;
        report.WeatherCondition = dto.WeatherCondition.Trim();
        report.Temperature = dto.Temperature;
        report.TotalWorkersCount = dto.TotalWorkersCount;
        report.WorkDoneSummary = dto.WorkDoneSummary.Trim();
        report.IssuesAndBlockers = Normalize(dto.IssuesAndBlockers);
        report.SafetyNotes = Normalize(dto.SafetyNotes);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await AddPhotosAsync(report, dto.PhotoFilePaths, cancellationToken);
        return await GetReportAsync(report.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteReportAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureWritePermission();
        var repository = _unitOfWork.Repository<DailyReport>();
        var report = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Silinmek istenen günlük rapor bulunamadı.", "DAILY_REPORT_NOT_FOUND");
        repository.Delete(report);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureWritePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageDailyReports(role))
        {
            throw new BusinessException("Günlük rapor yazma yetkiniz bulunmamaktadır. Bu işlem Admin, Proje Müdürü ve Şantiye Şefi rollerine açıktır.", "AUTH_FORBIDDEN");
        }
    }

    private static void Validate(int projectId, DateTime date, string weather, int workers, string work, IReadOnlyList<string> photoPaths)
    {
        if (projectId <= 0) throw new BusinessException("Geçerli bir şantiye seçiniz.", "DAILY_REPORT_PROJECT_REQUIRED");
        if (date.Date > DateTime.Today) throw new BusinessException("Günlük rapor tarihi gelecekte olamaz.", "DAILY_REPORT_DATE_INVALID");
        if (string.IsNullOrWhiteSpace(weather)) throw new BusinessException("Hava durumu zorunludur.", "DAILY_REPORT_WEATHER_REQUIRED");
        if (workers < 0) throw new BusinessException("İşçi sayısı negatif olamaz.", "DAILY_REPORT_WORKERS_INVALID");
        if (string.IsNullOrWhiteSpace(work)) throw new BusinessException("Yapılan iş bilgisi zorunludur.", "DAILY_REPORT_WORK_REQUIRED");
        ValidatePhotoFiles(photoPaths);
    }

    private async Task EnsureUniqueDateAsync(int projectId, DateTime date, int? excludedId, CancellationToken cancellationToken)
    {
        bool exists = await _unitOfWork.Repository<DailyReport>().AnyAsync(
            report => report.ProjectId == projectId && report.ReportDate == date.Date && (!excludedId.HasValue || report.Id != excludedId.Value),
            cancellationToken);
        if (exists) throw new BusinessException("Bu şantiye için seçilen tarihte günlük rapor zaten mevcut.", "DAILY_REPORT_DUPLICATE");
    }

    private async Task EnsureProjectExistsAsync(int projectId, CancellationToken cancellationToken)
    {
        bool exists = await _unitOfWork.Repository<Project>().AnyAsync(project => project.Id == projectId, cancellationToken);
        if (!exists) throw new BusinessException("Günlük raporun bağlı olduğu şantiye bulunamadı.", "DAILY_REPORT_PROJECT_NOT_FOUND");
    }

    private static void ValidatePhotoFiles(IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new BusinessException("Seçilen fotoğraf dosyası bulunamadı.", "DAILY_REPORT_PHOTO_NOT_FOUND");
            if (!AllowedExtensions.Contains(Path.GetExtension(path)))
                throw new BusinessException("Fotoğraf dosyaları yalnızca JPG veya PNG biçiminde olabilir.", "DAILY_REPORT_PHOTO_TYPE_INVALID");
            if (new FileInfo(path).Length > MaximumPhotoSize)
                throw new BusinessException("Her fotoğrafın boyutu en fazla 5 MB olabilir.", "DAILY_REPORT_PHOTO_TOO_LARGE");
        }
    }

    private async Task AddPhotosAsync(DailyReport report, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        if (paths.Count == 0) return;
        string uploadDirectory = Path.Combine(AppContext.BaseDirectory, "uploads");
        Directory.CreateDirectory(uploadDirectory);
        var createdFiles = new List<string>();
        try
        {
            var photos = new List<DailyReportPhoto>();
            foreach (var sourcePath in paths)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
                string fileName = $"daily-report-{report.Id}-{Guid.NewGuid():N}{extension}";
                string destination = Path.Combine(uploadDirectory, fileName);
                File.Copy(sourcePath, destination, overwrite: false);
                createdFiles.Add(destination);
                photos.Add(new DailyReportPhoto
                {
                    DailyReportId = report.Id,
                    FilePath = Path.Combine("uploads", fileName),
                    Caption = Path.GetFileNameWithoutExtension(sourcePath),
                    TakenAt = DateTime.UtcNow
                });
            }
            await _unitOfWork.Repository<DailyReportPhoto>().AddRangeAsync(photos, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            foreach (string file in createdFiles) File.Delete(file);
            throw;
        }
    }

    private async Task<DailyReportDto> GetReportAsync(int id, CancellationToken cancellationToken)
    {
        var report = await GetReportEntityAsync(id, cancellationToken)
            ?? throw new BusinessException("Günlük rapor kaydedildi ancak tekrar okunamadı.", "DAILY_REPORT_READ_FAILED");
        return MapToDto(report);
    }

    private async Task<DailyReport?> GetReportEntityAsync(int id, CancellationToken cancellationToken)
    {
        var reports = await _unitOfWork.Repository<DailyReport>().GetAsync(
            report => report.Id == id,
            null,
            cancellationToken,
            report => report.Project,
            report => report.PreparedByUser,
            report => report.Photos);
        return reports.FirstOrDefault();
    }

    private static DailyReportDto MapToDto(DailyReport report) => new(
        report.Id,
        report.ProjectId,
        report.Project.Name,
        report.ReportDate,
        report.WeatherCondition,
        report.Temperature,
        report.TotalWorkersCount,
        report.WorkDoneSummary,
        report.IssuesAndBlockers,
        report.SafetyNotes,
        report.PreparedByUser.FullName,
        report.Photos.OrderBy(photo => photo.TakenAt).Select(photo => new DailyReportPhotoDto(photo.Id, photo.FilePath, photo.Caption, photo.TakenAt)).ToList());

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
