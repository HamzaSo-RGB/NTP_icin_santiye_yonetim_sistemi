using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.DTOs;

public record UserDto(
    int Id,
    string Username,
    string FullName,
    string Email,
    int RoleId,
    string RoleName,
    RoleType RoleType,
    bool IsActive
);

public record LoginRequestDto(
    string Username,
    string Password
);

public record LoginResponseDto(
    bool Success,
    string Message,
    UserDto? User
);

public record ProjectDto(
    int Id,
    string Name,
    string ProjectCode,
    string Address,
    string City,
    DateTime StartDate,
    DateTime? EndDate,
    decimal Budget,
    ProjectStatus Status,
    string? Description,
    int TaskCount,
    decimal TotalExpense
);

public record CreateProjectDto(
    string Name,
    string ProjectCode,
    string Address,
    string City,
    DateTime StartDate,
    DateTime? EndDate,
    decimal Budget,
    ProjectStatus Status = ProjectStatus.Planlama,
    string? Description = null
);

public record UpdateProjectDto(
    int Id,
    string Name,
    string ProjectCode,
    string Address,
    string City,
    DateTime StartDate,
    DateTime? EndDate,
    decimal Budget,
    ProjectStatus Status,
    string? Description
);

public record EmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string IdentityNumber,
    string PhoneNumber,
    string? Email,
    string? Address,
    string Title,
    decimal DailyWage,
    string? Team,
    int? ProjectId,
    string? ProjectName,
    int? SubcontractorId,
    string? SubcontractorName,
    DateTime HireDate,
    DateTime? TerminationDate,
    bool IsActive
);

public record CreateEmployeeDto(
    string FirstName,
    string LastName,
    string IdentityNumber,
    string PhoneNumber,
    string? Email,
    string? Address,
    string Title,
    decimal DailyWage,
    string? Team,
    int? ProjectId = null,
    int? SubcontractorId = null,
    DateTime? HireDate = null
);

public record UpdateEmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string IdentityNumber,
    string PhoneNumber,
    string? Email,
    string? Address,
    string Title,
    decimal DailyWage,
    string? Team,
    int? ProjectId,
    int? SubcontractorId,
    DateTime HireDate,
    DateTime? TerminationDate
);

public record MaterialDto(
    int Id,
    string Code,
    string Name,
    MaterialCategory Category,
    MaterialUnit Unit,
    decimal MinimumStockLevel,
    decimal UnitPrice,
    decimal CurrentStock,
    string? Description
);

public record CreateMaterialDto(
    string Code,
    string Name,
    MaterialCategory Category,
    MaterialUnit Unit,
    decimal MinimumStockLevel,
    decimal UnitPrice,
    string? Description
);

public record UpdateMaterialDto(
    int Id,
    string Code,
    string Name,
    MaterialCategory Category,
    MaterialUnit Unit,
    decimal MinimumStockLevel,
    decimal UnitPrice,
    string? Description
);

public record WarehouseDto(
    int Id,
    string Code,
    string Name,
    int? ProjectId,
    string? ProjectName,
    string Location,
    int? ManagerEmployeeId
);

public record CreateWarehouseDto(
    string Code,
    string Name,
    int? ProjectId,
    string Location,
    int? ManagerEmployeeId
);

public record UpdateWarehouseDto(
    int Id,
    string Code,
    string Name,
    int? ProjectId,
    string Location,
    int? ManagerEmployeeId
);

public record StockBalanceDto(
    int MaterialId,
    string MaterialCode,
    string MaterialName,
    MaterialCategory Category,
    MaterialUnit Unit,
    int WarehouseId,
    string WarehouseName,
    int? ProjectId,
    decimal CurrentStock,
    decimal MinimumStockLevel
);

public record StockMovementDto(
    int Id,
    StockMovementType MovementType,
    int? ProjectId,
    string? ProjectName,
    int WarehouseId,
    string WarehouseName,
    int? DestinationWarehouseId,
    string? DestinationWarehouseName,
    int MaterialId,
    string MaterialName,
    string MaterialCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalAmount,
    DateTime MovementDate,
    string? DocumentNumber,
    string? Description
);

public record CreateStockMovementDto(
    StockMovementType MovementType,
    int? ProjectId,
    int WarehouseId,
    int? DestinationWarehouseId,
    int MaterialId,
    decimal Quantity,
    decimal UnitPrice,
    string? DocumentNumber,
    string? Description
);
