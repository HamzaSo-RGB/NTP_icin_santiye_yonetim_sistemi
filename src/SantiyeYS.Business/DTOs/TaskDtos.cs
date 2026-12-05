namespace SantiyeYS.Business.DTOs;

/// <summary>
/// Görev / İş kalemi görüntüleme veri transfer nesnesi.
/// </summary>
public record TaskDto(
    int Id,
    int ProjectId,
    string Title,
    string? Description,
    DateTime StartDate,
    DateTime EndDate,
    int ProgressPercentage,
    int? AssignedEmployeeId,
    string? AssignedEmployeeName,
    int? ParentId,
    int? PredecessorId,
    string? PredecessorTitle,
    bool HasChildren,
    int DurationDays,
    string ComputedStatus,
    int DelayDays
);

/// <summary>
/// Yeni görev oluşturma veri transfer nesnesi.
/// </summary>
public record CreateTaskDto(
    int ProjectId,
    string Title,
    string? Description,
    DateTime StartDate,
    DateTime EndDate,
    int ProgressPercentage = 0,
    int? AssignedEmployeeId = null,
    int? ParentId = null,
    int? PredecessorId = null
);

/// <summary>
/// Mevcut görevi güncelleme veri transfer nesnesi.
/// </summary>
public record UpdateTaskDto(
    int Id,
    int ProjectId,
    string Title,
    string? Description,
    DateTime StartDate,
    DateTime EndDate,
    int ProgressPercentage,
    int? AssignedEmployeeId,
    int? ParentId,
    int? PredecessorId
);
