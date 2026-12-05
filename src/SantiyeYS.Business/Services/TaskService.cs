using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Şantiye görevleri (WBS / Gantt) CRUD ve iş kuralları servis sözleşmesi.
/// </summary>
public interface ITaskService
{
    /// <summary>
    /// Belirtilen projeye (veya aktif şantiyeye) ait görevleri listeler.
    /// </summary>
    Task<IReadOnlyList<TaskDto>> GetTasksByProjectAsync(int? projectId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Kimliğe göre tek bir görevi getirir.
    /// </summary>
    Task<TaskDto?> GetTaskByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni görev oluşturur ve üst görev zincirini yeniden hesaplar.
    /// </summary>
    Task<TaskDto> CreateTaskAsync(CreateTaskDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut görevi günceller ve üst görev zincirini yeniden hesaplar.
    /// </summary>
    Task<TaskDto> UpdateTaskAsync(UpdateTaskDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Görevi ve varsa tüm alt görevlerini transaction içinde mantıksal olarak siler (Soft Delete).
    /// </summary>
    Task DeleteTaskAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Görev hiyerarşisi, bağımlılık, rollup ve yetkilendirme kurallarını uygulayan servis.
/// </summary>
public class TaskService : ITaskService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public TaskService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetTasksByProjectAsync(int? projectId = null, CancellationToken cancellationToken = default)
    {
        int? targetProjectId = projectId ?? _sessionContext.ActiveProjectId;

        var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(
            targetProjectId.HasValue ? t => t.ProjectId == targetProjectId.Value : null,
            q => q.OrderBy(t => t.StartDate).ThenBy(t => t.Id),
            cancellationToken,
            t => t.AssignedEmployee!,
            t => t.Predecessor!,
            t => t.SubTasks);

        return tasks.Select(MapToDto).ToList();
    }

    /// <inheritdoc />
    public async Task<TaskDto?> GetTaskByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var tasks = await _unitOfWork.Repository<ProjectTask>().GetAsync(
            t => t.Id == id,
            null,
            cancellationToken,
            t => t.AssignedEmployee!,
            t => t.Predecessor!,
            t => t.SubTasks);

        var task = tasks.FirstOrDefault();
        return task == null ? null : MapToDto(task);
    }

    /// <inheritdoc />
    public async Task<TaskDto> CreateTaskAsync(CreateTaskDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var allProjectTasks = (await _unitOfWork.Repository<ProjectTask>()
            .GetAsync(t => t.ProjectId == dto.ProjectId, cancellationToken)).ToList();

        await ValidateTaskAsync(
            taskId: null,
            dto.ProjectId,
            dto.Title,
            dto.StartDate,
            dto.EndDate,
            dto.ProgressPercentage,
            dto.AssignedEmployeeId,
            dto.ParentId,
            dto.PredecessorId,
            allProjectTasks,
            cancellationToken);

        var task = new ProjectTask
        {
            ProjectId = dto.ProjectId,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate.Date,
            ProgressPercentage = dto.ProgressPercentage,
            Status = DetermineEntityStatus(dto.ProgressPercentage),
            AssignedEmployeeId = dto.AssignedEmployeeId,
            ParentId = dto.ParentId,
            PredecessorId = dto.PredecessorId
        };

        await _unitOfWork.Repository<ProjectTask>().AddAsync(task, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (task.ParentId.HasValue)
        {
            await RecalculateParentChainAsync(task.ParentId.Value, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return await GetTaskByIdAsync(task.Id, cancellationToken) ?? MapToDto(task);
    }

    /// <inheritdoc />
    public async Task<TaskDto> UpdateTaskAsync(UpdateTaskDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var task = await _unitOfWork.Repository<ProjectTask>().GetByIdAsync(dto.Id, cancellationToken);
        if (task == null)
        {
            throw new BusinessException("Güncellenmek istenen görev bulunamadı.", "TASK_NOT_FOUND");
        }

        var allProjectTasks = (await _unitOfWork.Repository<ProjectTask>()
            .GetAsync(t => t.ProjectId == dto.ProjectId, cancellationToken)).ToList();

        bool hasChildren = allProjectTasks.Any(t => t.ParentId == dto.Id);
        if (hasChildren && dto.ProgressPercentage != task.ProgressPercentage)
        {
            throw new BusinessException(
                "Alt görevi bulunan bir görevin ilerlemesi elle değiştirilemez; alt görevlerden otomatik hesaplanır.",
                "TASK_PARENT_PROGRESS_READONLY");
        }

        await ValidateTaskAsync(
            taskId: dto.Id,
            dto.ProjectId,
            dto.Title,
            dto.StartDate,
            dto.EndDate,
            dto.ProgressPercentage,
            dto.AssignedEmployeeId,
            dto.ParentId,
            dto.PredecessorId,
            allProjectTasks,
            cancellationToken);

        int? oldParentId = task.ParentId;

        task.Title = dto.Title.Trim();
        task.Description = dto.Description?.Trim();
        if (!hasChildren)
        {
            task.StartDate = dto.StartDate.Date;
            task.EndDate = dto.EndDate.Date;
            task.ProgressPercentage = dto.ProgressPercentage;
            task.Status = DetermineEntityStatus(dto.ProgressPercentage);
        }
        task.AssignedEmployeeId = dto.AssignedEmployeeId;
        task.ParentId = dto.ParentId;
        task.PredecessorId = dto.PredecessorId;

        _unitOfWork.Repository<ProjectTask>().Update(task);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (oldParentId.HasValue && oldParentId != task.ParentId)
        {
            await RecalculateParentChainAsync(oldParentId.Value, cancellationToken);
        }
        if (task.ParentId.HasValue)
        {
            await RecalculateParentChainAsync(task.ParentId.Value, cancellationToken);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetTaskByIdAsync(task.Id, cancellationToken) ?? MapToDto(task);
    }

    /// <inheritdoc />
    public async Task DeleteTaskAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();

        var task = await _unitOfWork.Repository<ProjectTask>().GetByIdAsync(id, cancellationToken);
        if (task == null)
        {
            throw new BusinessException("Silinmek istenen görev bulunamadı.", "TASK_NOT_FOUND");
        }

        int? parentId = task.ParentId;
        var allProjectTasks = (await _unitOfWork.Repository<ProjectTask>()
            .GetAsync(t => t.ProjectId == task.ProjectId, cancellationToken)).ToList();

        var idsToDelete = new HashSet<int> { id };
        CollectDescendantIds(id, allProjectTasks, idsToDelete);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (int deleteId in idsToDelete)
            {
                var entity = await _unitOfWork.Repository<ProjectTask>().GetByIdAsync(deleteId, cancellationToken);
                if (entity != null)
                {
                    _unitOfWork.Repository<ProjectTask>().Delete(entity);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (parentId.HasValue && !idsToDelete.Contains(parentId.Value))
            {
                await RecalculateParentChainAsync(parentId.Value, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole.HasValue && !_authorizationService.CanManageTasks(_sessionContext.CurrentRole.Value))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin, Proje Müdürü ve Şantiye Şefi görev ekleyebilir, düzenleyebilir veya silebilir.",
                "AUTH_FORBIDDEN");
        }
    }

    private async Task ValidateTaskAsync(
        int? taskId,
        int projectId,
        string title,
        DateTime startDate,
        DateTime endDate,
        int progressPercentage,
        int? assignedEmployeeId,
        int? parentId,
        int? predecessorId,
        List<ProjectTask> projectTasks,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new BusinessException("Görev adı zorunludur.", "TASK_TITLE_EMPTY");
        }

        if (endDate.Date < startDate.Date)
        {
            throw new BusinessException("Bitiş tarihi, başlangıç tarihinden önce olamaz.", "TASK_DATE_INVALID");
        }

        if (progressPercentage < 0 || progressPercentage > 100)
        {
            throw new BusinessException("İlerleme yüzdesi 0 ile 100 arasında olmalıdır.", "TASK_PROGRESS_INVALID");
        }

        if (assignedEmployeeId.HasValue)
        {
            bool empExists = await _unitOfWork.Repository<Employee>().AnyAsync(e => e.Id == assignedEmployeeId.Value, cancellationToken);
            if (!empExists)
            {
                throw new BusinessException("Seçilen sorumlu personel bulunamadı.", "TASK_EMPLOYEE_NOT_FOUND");
            }
        }

        var taskMap = projectTasks.ToDictionary(t => t.Id);

        if (parentId.HasValue)
        {
            if (taskId.HasValue && parentId.Value == taskId.Value)
            {
                throw new BusinessException("Bir görev kendisinin üst görevi olamaz.", "TASK_SELF_PARENT");
            }

            if (!taskMap.TryGetValue(parentId.Value, out var parentTask))
            {
                throw new BusinessException("Seçilen üst görev bu projede bulunamadı.", "TASK_PARENT_NOT_FOUND");
            }

            if (taskId.HasValue)
            {
                var descendants = new HashSet<int>();
                CollectDescendantIds(taskId.Value, projectTasks, descendants);
                if (descendants.Contains(parentId.Value))
                {
                    throw new BusinessException("Bir görevin alt ağacındaki bir görev üst görev olarak seçilemez.", "TASK_CIRCULAR_PARENT");
                }
            }

            bool parentHasChildren = projectTasks.Any(t => t.ParentId == parentId.Value && (!taskId.HasValue || t.Id != taskId.Value));
            if (!parentHasChildren && (startDate.Date < parentTask.StartDate.Date || endDate.Date > parentTask.EndDate.Date))
            {
                throw new BusinessException("Alt görevin tarihleri üst görevin tarih aralığı dışına taşamaz.", "TASK_CHILD_OUT_OF_PARENT_RANGE");
            }
        }

        if (predecessorId.HasValue)
        {
            if (taskId.HasValue && predecessorId.Value == taskId.Value)
            {
                throw new BusinessException("Bir görev kendisinin öncülü olamaz.", "TASK_SELF_PREDECESSOR");
            }

            if (!taskMap.TryGetValue(predecessorId.Value, out var predecessorTask))
            {
                throw new BusinessException("Seçilen öncül görev bu projede bulunamadı.", "TASK_PREDECESSOR_NOT_FOUND");
            }

            if (taskId.HasValue)
            {
                var descendants = new HashSet<int>();
                CollectDescendantIds(taskId.Value, projectTasks, descendants);
                if (descendants.Contains(predecessorId.Value))
                {
                    throw new BusinessException("Bir görev kendi alt görevinin ardılı olamaz (döngüsel bağımlılık).", "TASK_CIRCULAR_DEPENDENCY");
                }

                if (HasPredecessorCycle(taskId.Value, predecessorId.Value, taskMap))
                {
                    throw new BusinessException("Döngüsel bağımlılık tespit edildi: bir görev kendi ardılının öncülü olamaz.", "TASK_CIRCULAR_DEPENDENCY");
                }
            }

            if (startDate.Date < predecessorTask.EndDate.Date)
            {
                throw new BusinessException("Ardıl görevin başlangıç tarihi, öncül görevin bitiş tarihinden önce olamaz.", "TASK_PREDECESSOR_DATE_INVALID");
            }
        }
    }

    private static bool HasPredecessorCycle(int targetTaskId, int startPredecessorId, Dictionary<int, ProjectTask> taskMap)
    {
        var visited = new HashSet<int>();
        int? current = startPredecessorId;
        while (current.HasValue)
        {
            if (current.Value == targetTaskId)
            {
                return true;
            }
            if (!visited.Add(current.Value))
            {
                return true;
            }
            current = taskMap.TryGetValue(current.Value, out var t) ? t.PredecessorId : null;
        }
        return false;
    }

    private static void CollectDescendantIds(int parentId, List<ProjectTask> allTasks, HashSet<int> collected)
    {
        foreach (var child in allTasks.Where(t => t.ParentId == parentId))
        {
            if (collected.Add(child.Id))
            {
                CollectDescendantIds(child.Id, allTasks, collected);
            }
        }
    }

    private async Task RecalculateParentChainAsync(int parentId, CancellationToken cancellationToken)
    {
        int? currentParentId = parentId;
        while (currentParentId.HasValue)
        {
            var parent = await _unitOfWork.Repository<ProjectTask>().GetByIdAsync(currentParentId.Value, cancellationToken);
            if (parent == null)
            {
                break;
            }

            var children = (await _unitOfWork.Repository<ProjectTask>()
                .GetAsync(t => t.ParentId == parent.Id, cancellationToken)).ToList();

            if (children.Count > 0)
            {
                parent.StartDate = children.Min(c => c.StartDate);
                parent.EndDate = children.Max(c => c.EndDate);

                long totalWeight = 0;
                long weightedProgress = 0;
                foreach (var child in children)
                {
                    long duration = Math.Max(1, (child.EndDate.Date - child.StartDate.Date).Days + 1);
                    totalWeight += duration;
                    weightedProgress += child.ProgressPercentage * duration;
                }

                parent.ProgressPercentage = totalWeight > 0
                    ? (int)Math.Round((double)weightedProgress / totalWeight)
                    : 0;
                parent.Status = DetermineEntityStatus(parent.ProgressPercentage);

                _unitOfWork.Repository<ProjectTask>().Update(parent);
            }

            currentParentId = parent.ParentId;
        }
    }

    private static ProjectTaskStatus DetermineEntityStatus(int progress)
    {
        if (progress <= 0) return ProjectTaskStatus.Baslamadi;
        if (progress >= 100) return ProjectTaskStatus.Tamamlandi;
        return ProjectTaskStatus.DevamEdiyor;
    }

    private static TaskDto MapToDto(ProjectTask t)
    {
        int durationDays = Math.Max(1, (t.EndDate.Date - t.StartDate.Date).Days + 1);
        bool isDelayed = t.EndDate.Date < DateTime.Today && t.ProgressPercentage < 100;
        int delayDays = isDelayed ? (DateTime.Today - t.EndDate.Date).Days : 0;

        string computedStatus = isDelayed
            ? "Gecikmiş"
            : t.ProgressPercentage >= 100
                ? "Tamamlandı"
                : t.ProgressPercentage <= 0
                    ? "Başlamadı"
                    : "Devam Ediyor";

        bool hasChildren = t.SubTasks != null && t.SubTasks.Any(st => !st.IsDeleted);

        return new TaskDto(
            t.Id,
            t.ProjectId,
            t.Title,
            t.Description,
            t.StartDate,
            t.EndDate,
            t.ProgressPercentage,
            t.AssignedEmployeeId,
            t.AssignedEmployee?.FullName,
            t.ParentId,
            t.PredecessorId,
            t.Predecessor?.Title,
            hasChildren,
            durationDays,
            computedStatus,
            delayDays
        );
    }
}
