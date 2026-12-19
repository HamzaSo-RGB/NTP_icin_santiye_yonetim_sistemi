using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Depo kayıtlarını yönetme sözleşmesi.
/// </summary>
public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<WarehouseDto?> GetWarehouseByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<WarehouseDto> CreateWarehouseAsync(CreateWarehouseDto dto, CancellationToken cancellationToken = default);
    Task<WarehouseDto> UpdateWarehouseAsync(UpdateWarehouseDto dto, CancellationToken cancellationToken = default);
    Task DeleteWarehouseAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Depo kayıtlarının doğrulama ve iş kurallarını uygular.
/// </summary>
public sealed class WarehouseService : IWarehouseService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public WarehouseService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var warehouses = await _unitOfWork.Repository<Warehouse>().GetAsync(
            projectId.HasValue ? warehouse => warehouse.ProjectId == projectId || warehouse.ProjectId == null : null,
            query => query.OrderBy(warehouse => warehouse.Name),
            cancellationToken,
            warehouse => warehouse.Project!);

        return warehouses.Select(MapToDto).ToList();
    }

    public async Task<WarehouseDto?> GetWarehouseByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var warehouses = await _unitOfWork.Repository<Warehouse>().GetAsync(
            warehouse => warehouse.Id == id,
            null,
            cancellationToken,
            warehouse => warehouse.Project!);
        var warehouse = warehouses.FirstOrDefault();
        return warehouse == null ? null : MapToDto(warehouse);
    }

    public async Task<WarehouseDto> CreateWarehouseAsync(
        CreateWarehouseDto dto,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateAsync(dto.Code, dto.Name, dto.ProjectId, dto.ManagerEmployeeId, null, cancellationToken);

        var warehouse = new Warehouse
        {
            Code = dto.Code.Trim().ToUpperInvariant(),
            Name = dto.Name.Trim(),
            ProjectId = dto.ProjectId,
            Location = dto.Location.Trim(),
            ManagerEmployeeId = dto.ManagerEmployeeId
        };
        await _unitOfWork.Repository<Warehouse>().AddAsync(warehouse, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken)
            ?? throw new BusinessException("Oluşturulan depo kaydı yüklenemedi.", "WAREHOUSE_LOAD_FAILED");
    }

    public async Task<WarehouseDto> UpdateWarehouseAsync(
        UpdateWarehouseDto dto,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Warehouse>();
        var warehouse = await repository.GetByIdAsync(dto.Id, cancellationToken)
            ?? throw new BusinessException("Güncellenecek depo bulunamadı.", "WAREHOUSE_NOT_FOUND");

        if (warehouse.ProjectId != dto.ProjectId && await HasMovementsAsync(dto.Id, cancellationToken))
        {
            throw new BusinessException("Stok hareketi bulunan deponun şantiyesi değiştirilemez.", "WAREHOUSE_PROJECT_IN_USE");
        }

        await ValidateAsync(dto.Code, dto.Name, dto.ProjectId, dto.ManagerEmployeeId, dto.Id, cancellationToken);
        warehouse.Code = dto.Code.Trim().ToUpperInvariant();
        warehouse.Name = dto.Name.Trim();
        warehouse.ProjectId = dto.ProjectId;
        warehouse.Location = dto.Location.Trim();
        warehouse.ManagerEmployeeId = dto.ManagerEmployeeId;
        repository.Update(warehouse);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetWarehouseByIdAsync(warehouse.Id, cancellationToken)
            ?? throw new BusinessException("Güncellenen depo kaydı yüklenemedi.", "WAREHOUSE_LOAD_FAILED");
    }

    public async Task DeleteWarehouseAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Warehouse>();
        var warehouse = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Silinmek istenen depo bulunamadı.", "WAREHOUSE_NOT_FOUND");

        if (await HasMovementsAsync(id, cancellationToken))
        {
            throw new BusinessException("Stok hareketi bulunan depo silinemez.", "WAREHOUSE_IN_USE");
        }

        repository.Delete(warehouse);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateAsync(
        string code,
        string name,
        int? projectId,
        int? managerEmployeeId,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException("Depo kodu ve adı zorunludur.", "WAREHOUSE_REQUIRED_FIELDS");
        }

        bool codeExists = await _unitOfWork.Repository<Warehouse>().AnyAsync(
            warehouse => warehouse.Code == code.Trim().ToUpperInvariant() && (!excludeId.HasValue || warehouse.Id != excludeId.Value),
            cancellationToken);
        if (codeExists)
        {
            throw new BusinessException("Bu depo kodu başka bir kayıt tarafından kullanılıyor.", "WAREHOUSE_CODE_DUPLICATE");
        }

        if (projectId.HasValue && await _unitOfWork.Repository<Project>().GetByIdAsync(projectId.Value, cancellationToken) == null)
        {
            throw new BusinessException("Seçilen şantiye bulunamadı.", "PROJECT_NOT_FOUND");
        }

        if (managerEmployeeId.HasValue && await _unitOfWork.Repository<Employee>().GetByIdAsync(managerEmployeeId.Value, cancellationToken) == null)
        {
            throw new BusinessException("Seçilen depo sorumlusu bulunamadı.", "EMPLOYEE_NOT_FOUND");
        }
    }

    private async Task<bool> HasMovementsAsync(int warehouseId, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Repository<StockMovement>().AnyAsync(
            movement => movement.WarehouseId == warehouseId || movement.DestinationWarehouseId == warehouseId,
            cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Depo yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private static WarehouseDto MapToDto(Warehouse warehouse)
    {
        return new WarehouseDto(
            warehouse.Id,
            warehouse.Code,
            warehouse.Name,
            warehouse.ProjectId,
            warehouse.Project?.Name,
            warehouse.Location,
            warehouse.ManagerEmployeeId);
    }
}
