using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetAllProjectsAsync(CancellationToken cancellationToken = default);
    Task<ProjectDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto, CancellationToken cancellationToken = default);
    Task DeleteProjectAsync(int id, CancellationToken cancellationToken = default);
}

public class ProjectService : IProjectService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProjectService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<IReadOnlyList<ProjectDto>> GetAllProjectsAsync(CancellationToken cancellationToken = default)
    {
        var projects = await _unitOfWork.Repository<Project>().GetAsync(
            null,
            q => q.OrderByDescending(p => p.CreatedAt),
            cancellationToken,
            p => p.Tasks,
            p => p.Expenses);

        return projects.Select(p => new ProjectDto(
            p.Id,
            p.Name,
            p.ProjectCode,
            p.Address,
            p.City,
            p.StartDate,
            p.EndDate,
            p.Budget,
            p.Status,
            p.Tasks.Count,
            p.Expenses.Sum(e => e.Amount)
        )).ToList();
    }

    public async Task<ProjectDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var projects = await _unitOfWork.Repository<Project>().GetAsync(
            p => p.Id == id,
            null,
            cancellationToken,
            p => p.Tasks,
            p => p.Expenses);

        var p = projects.FirstOrDefault();
        if (p == null) return null;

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
            p.Tasks.Count,
            p.Expenses.Sum(e => e.Amount)
        );
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BusinessException("Şantiye / Proje adı zorunludur.", "PROJECT_NAME_EMPTY");

        if (string.IsNullOrWhiteSpace(dto.ProjectCode))
            throw new BusinessException("Şantiye / Proje kodu zorunludur.", "PROJECT_CODE_EMPTY");

        if (dto.Budget <= 0)
            throw new BusinessException("Proje bütçesi sıfırdan büyük olmalıdır.", "PROJECT_BUDGET_INVALID");

        bool codeExists = await _unitOfWork.Repository<Project>().AnyAsync(p => p.ProjectCode == dto.ProjectCode.Trim(), cancellationToken);
        if (codeExists)
            throw new BusinessException($"'{dto.ProjectCode}' koduna sahip başka bir şantiye projesi zaten mevcut.", "PROJECT_CODE_DUPLICATE");

        var project = new Project
        {
            Name = dto.Name.Trim(),
            ProjectCode = dto.ProjectCode.Trim().ToUpperInvariant(),
            Address = dto.Address.Trim(),
            City = dto.City.Trim(),
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Budget = dto.Budget,
            Status = ProjectStatus.Planlama
        };

        await _unitOfWork.Repository<Project>().AddAsync(project, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ProjectDto(
            project.Id,
            project.Name,
            project.ProjectCode,
            project.Address,
            project.City,
            project.StartDate,
            project.EndDate,
            project.Budget,
            project.Status,
            0,
            0
        );
    }

    public async Task DeleteProjectAsync(int id, CancellationToken cancellationToken = default)
    {
        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(id, cancellationToken);
        if (project == null)
            throw new BusinessException("Silinmek istenen şantiye projesi bulunamadı.", "PROJECT_NOT_FOUND");

        _unitOfWork.Repository<Project>().Delete(project);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
