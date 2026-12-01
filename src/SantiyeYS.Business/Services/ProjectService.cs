using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Şantiye / Proje CRUD ve iş kuralları servis sözleşmesi.
/// </summary>
public interface IProjectService
{
    /// <summary>
    /// Tüm aktif şantiye projelerini listeler.
    /// </summary>
    Task<IReadOnlyList<ProjectDto>> GetAllProjectsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Kimliğe göre şantiye projesini getirir.
    /// </summary>
    Task<ProjectDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni şantiye projesi oluşturur.
    /// </summary>
    Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut şantiye projesini günceller.
    /// </summary>
    Task<ProjectDto> UpdateProjectAsync(UpdateProjectDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Projeye bağlı alt kayıt (görev, rapor, harcama, depo, puantaj, sözleşme vb.) sayısını döner.
    /// </summary>
    Task<int> GetRelatedRecordCountAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Şantiye projesini mantıksal olarak siler (Soft Delete).
    /// </summary>
    Task DeleteProjectAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Şantiye / Proje iş kuralları ve veri yönetimi servisi.
/// </summary>
public class ProjectService : IProjectService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public ProjectService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProjectDto>> GetAllProjectsAsync(CancellationToken cancellationToken = default)
    {
        var projects = await _unitOfWork.Repository<Project>().GetAsync(
            null,
            q => q.OrderByDescending(p => p.CreatedAt),
            cancellationToken,
            p => p.Tasks,
            p => p.Expenses);

        return projects.Select(MapToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<ProjectDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var projects = await _unitOfWork.Repository<Project>().GetAsync(
            p => p.Id == id,
            null,
            cancellationToken,
            p => p.Tasks,
            p => p.Expenses);

        var project = projects.FirstOrDefault();
        return project == null ? null : MapToDto(project);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateProjectRulesAsync(dto.Name, dto.ProjectCode, dto.StartDate, dto.EndDate, dto.Budget, excludeId: null, cancellationToken);

        var project = new Project
        {
            Name = dto.Name.Trim(),
            ProjectCode = dto.ProjectCode.Trim().ToUpperInvariant(),
            Address = dto.Address?.Trim() ?? string.Empty,
            City = string.IsNullOrWhiteSpace(dto.City) ? "Belirtilmedi" : dto.City.Trim(),
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate?.Date,
            Budget = dto.Budget,
            Status = dto.Status,
            Description = dto.Description?.Trim()
        };

        await _unitOfWork.Repository<Project>().AddAsync(project, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(project);
    }

    /// <inheritdoc />
    public async Task<ProjectDto> UpdateProjectAsync(UpdateProjectDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(dto.Id, cancellationToken);
        if (project == null)
        {
            throw new BusinessException("Güncellenmek istenen şantiye projesi bulunamadı.", "PROJECT_NOT_FOUND");
        }

        await ValidateProjectRulesAsync(dto.Name, dto.ProjectCode, dto.StartDate, dto.EndDate, dto.Budget, excludeId: dto.Id, cancellationToken);

        project.Name = dto.Name.Trim();
        project.ProjectCode = dto.ProjectCode.Trim().ToUpperInvariant();
        project.Address = dto.Address?.Trim() ?? string.Empty;
        project.City = string.IsNullOrWhiteSpace(dto.City) ? "Belirtilmedi" : dto.City.Trim();
        project.StartDate = dto.StartDate.Date;
        project.EndDate = dto.EndDate?.Date;
        project.Budget = dto.Budget;
        project.Status = dto.Status;
        project.Description = dto.Description?.Trim();

        _unitOfWork.Repository<Project>().Update(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetProjectByIdAsync(project.Id, cancellationToken) ?? MapToDto(project);
    }

    /// <inheritdoc />
    public async Task<int> GetRelatedRecordCountAsync(int id, CancellationToken cancellationToken = default)
    {
        var taskCount = await _unitOfWork.Repository<ProjectTask>().CountAsync(t => t.ProjectId == id, cancellationToken);
        var reportCount = await _unitOfWork.Repository<DailyReport>().CountAsync(r => r.ProjectId == id, cancellationToken);
        var warehouseCount = await _unitOfWork.Repository<Warehouse>().CountAsync(w => w.ProjectId == id, cancellationToken);
        var stockCount = await _unitOfWork.Repository<StockMovement>().CountAsync(s => s.ProjectId == id, cancellationToken);
        var expenseCount = await _unitOfWork.Repository<Expense>().CountAsync(e => e.ProjectId == id, cancellationToken);
        var contractCount = await _unitOfWork.Repository<Contract>().CountAsync(c => c.ProjectId == id, cancellationToken);

        return taskCount + reportCount + warehouseCount + stockCount + expenseCount + contractCount;
    }

    /// <inheritdoc />
    public async Task DeleteProjectAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(id, cancellationToken);
        if (project == null)
        {
            throw new BusinessException("Silinmek istenen şantiye projesi bulunamadı.", "PROJECT_NOT_FOUND");
        }

        _unitOfWork.Repository<Project>().Delete(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole.HasValue && !_authorizationService.CanManageProjects(_sessionContext.CurrentRole.Value))
        {
            throw new BusinessException("Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin ve Proje Müdürü şantiye ekleyebilir, düzenleyebilir veya silebilir.", "AUTH_FORBIDDEN");
        }
    }

    private async Task ValidateProjectRulesAsync(
        string name,
        string projectCode,
        DateTime startDate,
        DateTime? endDate,
        decimal budget,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException("Şantiye / Proje adı zorunludur.", "PROJECT_NAME_EMPTY");
        }

        if (string.IsNullOrWhiteSpace(projectCode))
        {
            throw new BusinessException("Şantiye / Proje kodu zorunludur.", "PROJECT_CODE_EMPTY");
        }

        if (endDate.HasValue && endDate.Value.Date < startDate.Date)
        {
            throw new BusinessException("Bitiş tarihi, başlangıç tarihinden önce olamaz.", "PROJECT_DATE_INVALID");
        }

        if (budget < 0)
        {
            throw new BusinessException("Proje bütçesi 0 veya daha büyük olmalıdır.", "PROJECT_BUDGET_INVALID");
        }

        var normalizedName = name.Trim();
        bool nameExists = await _unitOfWork.Repository<Project>().AnyAsync(
            p => p.Name == normalizedName && (!excludeId.HasValue || p.Id != excludeId.Value),
            cancellationToken);

        if (nameExists)
        {
            throw new BusinessException($"'{normalizedName}' adına sahip başka bir şantiye projesi zaten mevcut.", "PROJECT_NAME_DUPLICATE");
        }

        var normalizedCode = projectCode.Trim().ToUpperInvariant();
        bool codeExists = await _unitOfWork.Repository<Project>().AnyAsync(
            p => p.ProjectCode == normalizedCode && (!excludeId.HasValue || p.Id != excludeId.Value),
            cancellationToken);

        if (codeExists)
        {
            throw new BusinessException($"'{normalizedCode}' koduna sahip başka bir şantiye projesi zaten mevcut.", "PROJECT_CODE_DUPLICATE");
        }
    }

    private static ProjectDto MapToDto(Project p)
    {
        return new ProjectDto(
            p.Id,
            p.Name,
            p.ProjectCode,
            p.Address,
            p.City,
            p.StartDate,
            p.EndDate,
            p.Budget,
            p.Status,
            p.Description,
            p.Tasks?.Count ?? 0,
            p.Expenses?.Sum(e => e.Amount) ?? 0
        );
    }
}
