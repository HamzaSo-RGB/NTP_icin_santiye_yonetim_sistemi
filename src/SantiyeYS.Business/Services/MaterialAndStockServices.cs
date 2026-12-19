using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

public interface IMaterialService
{
    Task<IReadOnlyList<MaterialDto>> GetAllMaterialsAsync(CancellationToken cancellationToken = default);
    Task<MaterialDto?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<MaterialDto> CreateMaterialAsync(CreateMaterialDto dto, CancellationToken cancellationToken = default);
    Task<MaterialDto> UpdateMaterialAsync(UpdateMaterialDto dto, CancellationToken cancellationToken = default);
    Task DeleteMaterialAsync(int id, CancellationToken cancellationToken = default);
}

public interface IStockService
{
    Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<StockMovementDto> RecordMovementAsync(CreateStockMovementDto dto, CancellationToken cancellationToken = default);
}

public sealed class MaterialService : IMaterialService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public MaterialService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<MaterialDto>> GetAllMaterialsAsync(CancellationToken cancellationToken = default)
    {
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            null,
            query => query.OrderBy(material => material.Name),
            cancellationToken,
            material => material.StockMovements);
        return materials.Select(MapToDto).ToList();
    }

    public async Task<MaterialDto?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            material => material.Id == id,
            null,
            cancellationToken,
            material => material.StockMovements);
        var material = materials.FirstOrDefault();
        return material == null ? null : MapToDto(material);
    }

    public async Task<MaterialDto> CreateMaterialAsync(CreateMaterialDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateAsync(dto.Code, dto.Name, dto.Category, dto.Unit, dto.MinimumStockLevel, dto.UnitPrice, null, cancellationToken);

        var material = new Material
        {
            Code = dto.Code.Trim().ToUpperInvariant(),
            Name = dto.Name.Trim(),
            Category = dto.Category,
            Unit = dto.Unit,
            MinimumStockLevel = dto.MinimumStockLevel,
            UnitPrice = dto.UnitPrice,
            Description = dto.Description?.Trim()
        };
        await _unitOfWork.Repository<Material>().AddAsync(material, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(material);
    }

    public async Task<MaterialDto> UpdateMaterialAsync(UpdateMaterialDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Material>();
        var material = await repository.GetByIdAsync(dto.Id, cancellationToken)
            ?? throw new BusinessException("Güncellenecek malzeme bulunamadı.", "MATERIAL_NOT_FOUND");
        await ValidateAsync(dto.Code, dto.Name, dto.Category, dto.Unit, dto.MinimumStockLevel, dto.UnitPrice, dto.Id, cancellationToken);

        material.Code = dto.Code.Trim().ToUpperInvariant();
        material.Name = dto.Name.Trim();
        material.Category = dto.Category;
        material.Unit = dto.Unit;
        material.MinimumStockLevel = dto.MinimumStockLevel;
        material.UnitPrice = dto.UnitPrice;
        material.Description = dto.Description?.Trim();
        repository.Update(material);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetMaterialByIdAsync(material.Id, cancellationToken)
            ?? throw new BusinessException("Güncellenen malzeme kaydı yüklenemedi.", "MATERIAL_LOAD_FAILED");
    }

    public async Task DeleteMaterialAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Material>();
        var material = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Silinmek istenen malzeme bulunamadı.", "MATERIAL_NOT_FOUND");
        bool hasMovements = await _unitOfWork.Repository<StockMovement>().AnyAsync(
            movement => movement.MaterialId == id,
            cancellationToken);
        bool hasRequests = await _unitOfWork.Repository<PurchaseRequestItem>().AnyAsync(
            item => item.MaterialId == id,
            cancellationToken);
        bool hasOrders = await _unitOfWork.Repository<PurchaseOrderItem>().AnyAsync(
            item => item.MaterialId == id,
            cancellationToken);
        if (hasMovements || hasRequests || hasOrders)
        {
            throw new BusinessException("Stok veya satın alma kaydı bulunan malzeme silinemez.", "MATERIAL_IN_USE");
        }

        repository.Delete(material);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateAsync(
        string code,
        string name,
        MaterialCategory category,
        MaterialUnit unit,
        decimal minimumStock,
        decimal unitPrice,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessException("Malzeme kodu ve adı zorunludur.", "MATERIAL_REQUIRED_FIELDS");
        }
        if (!Enum.IsDefined(category) || !Enum.IsDefined(unit) || minimumStock < 0 || unitPrice < 0)
        {
            throw new BusinessException("Kategori, birim, minimum stok ve birim fiyat değerlerini kontrol ediniz.", "MATERIAL_VALUES_INVALID");
        }

        string normalizedCode = code.Trim().ToUpperInvariant();
        bool codeExists = await _unitOfWork.Repository<Material>().AnyAsync(
            material => material.Code == normalizedCode && (!excludeId.HasValue || material.Id != excludeId.Value),
            cancellationToken);
        if (codeExists)
        {
            throw new BusinessException($"'{normalizedCode}' koduna sahip malzeme kartı zaten mevcut.", "MATERIAL_CODE_DUPLICATE");
        }
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Malzeme yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private static MaterialDto MapToDto(Material material)
    {
        decimal currentStock = material.StockMovements.Sum(movement => movement.MovementType switch
        {
            StockMovementType.Giris or StockMovementType.Iade => movement.Quantity,
            StockMovementType.Cikis => -movement.Quantity,
            _ => 0m
        });
        return new MaterialDto(
            material.Id,
            material.Code,
            material.Name,
            material.Category,
            material.Unit,
            material.MinimumStockLevel,
            material.UnitPrice,
            currentStock,
            material.Description);
    }
}

public sealed class StockService : IStockService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public StockService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(
            projectId.HasValue ? movement => movement.ProjectId == projectId.Value : null,
            query => query.OrderByDescending(movement => movement.MovementDate),
            cancellationToken,
            movement => movement.Project!,
            movement => movement.Warehouse,
            movement => movement.DestinationWarehouse!,
            movement => movement.Material);
        return movements.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<StockBalanceDto>> GetStockBalancesAsync(
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var warehouses = await _unitOfWork.Repository<Warehouse>().GetAsync(
            projectId.HasValue ? warehouse => warehouse.ProjectId == projectId || warehouse.ProjectId == null : null,
            query => query.OrderBy(warehouse => warehouse.Name),
            cancellationToken);
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            null,
            query => query.OrderBy(material => material.Name),
            cancellationToken);
        var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(null, null, cancellationToken);

        return warehouses.SelectMany(warehouse => materials.Select(material => new StockBalanceDto(
            material.Id,
            material.Code,
            material.Name,
            material.Category,
            material.Unit,
            warehouse.Id,
            warehouse.Name,
            warehouse.ProjectId,
            GetWarehouseBalance(movements, material.Id, warehouse.Id),
            material.MinimumStockLevel))).ToList();
    }

    public async Task<StockMovementDto> RecordMovementAsync(
        CreateStockMovementDto dto,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        if (!Enum.IsDefined(dto.MovementType) || dto.Quantity <= 0 || dto.UnitPrice < 0)
        {
            throw new BusinessException("Hareket türü geçerli olmalı, miktar sıfırdan büyük ve birim fiyat negatif olmamalıdır.", "STOCK_VALUES_INVALID");
        }
        if (dto.ProjectId is not int projectId)
        {
            throw new BusinessException("Stok hareketi için şantiye seçiniz.", "STOCK_PROJECT_REQUIRED");
        }

        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(projectId, cancellationToken)
            ?? throw new BusinessException("Seçilen şantiye bulunamadı.", "PROJECT_NOT_FOUND");
        var material = await _unitOfWork.Repository<Material>().GetByIdAsync(dto.MaterialId, cancellationToken)
            ?? throw new BusinessException("İşlem yapılacak malzeme bulunamadı.", "MATERIAL_NOT_FOUND");
        var warehouse = await _unitOfWork.Repository<Warehouse>().GetByIdAsync(dto.WarehouseId, cancellationToken)
            ?? throw new BusinessException("Seçilen kaynak depo bulunamadı.", "WAREHOUSE_NOT_FOUND");
        ValidateWarehouseProject(warehouse, projectId);

        Warehouse? destination = null;
        if (dto.MovementType == StockMovementType.Transfer)
        {
            if (dto.DestinationWarehouseId is not int destinationId || destinationId == warehouse.Id)
            {
                throw new BusinessException("Transfer için kaynak ve hedef depolar farklı seçilmelidir.", "STOCK_TRANSFER_WAREHOUSE_INVALID");
            }
            destination = await _unitOfWork.Repository<Warehouse>().GetByIdAsync(destinationId, cancellationToken)
                ?? throw new BusinessException("Seçilen hedef depo bulunamadı.", "WAREHOUSE_NOT_FOUND");
            ValidateWarehouseProject(destination, projectId);
        }
        else if (dto.DestinationWarehouseId.HasValue)
        {
            throw new BusinessException("Hedef depo yalnızca transfer hareketinde seçilebilir.", "STOCK_DESTINATION_INVALID");
        }

        if (dto.MovementType is StockMovementType.Cikis or StockMovementType.Transfer)
        {
            var existingMovements = await _unitOfWork.Repository<StockMovement>().GetAsync(
                movement => movement.MaterialId == material.Id,
                null,
                cancellationToken);
            decimal availableQuantity = GetWarehouseBalance(existingMovements, material.Id, warehouse.Id);
            if (dto.Quantity > availableQuantity)
            {
                throw new BusinessException(
                    $"Yetersiz stok! Mevcut stok: {availableQuantity} {material.Unit}, istenen miktar: {dto.Quantity} {material.Unit}.",
                    "STOCK_INSUFFICIENT");
            }
        }

        decimal unitPrice = dto.UnitPrice > 0 ? dto.UnitPrice : material.UnitPrice;
        var movement = new StockMovement
        {
            MovementType = dto.MovementType,
            ProjectId = projectId,
            WarehouseId = warehouse.Id,
            DestinationWarehouseId = destination?.Id,
            MaterialId = material.Id,
            Quantity = dto.Quantity,
            UnitPrice = unitPrice,
            TotalAmount = dto.Quantity * unitPrice,
            MovementDate = DateTime.UtcNow,
            DocumentNumber = dto.DocumentNumber?.Trim(),
            Description = dto.Description?.Trim()
        };
        await _unitOfWork.Repository<StockMovement>().AddAsync(movement, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new StockMovementDto(
            movement.Id,
            movement.MovementType,
            project.Id,
            project.Name,
            warehouse.Id,
            warehouse.Name,
            destination?.Id,
            destination?.Name,
            material.Id,
            material.Name,
            material.Code,
            movement.Quantity,
            movement.UnitPrice,
            movement.TotalAmount,
            movement.MovementDate,
            movement.DocumentNumber,
            movement.Description);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Stok hareketi oluşturma yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private static void ValidateWarehouseProject(Warehouse warehouse, int projectId)
    {
        if (warehouse.ProjectId.HasValue && warehouse.ProjectId.Value != projectId)
        {
            throw new BusinessException("Seçilen depo farklı bir şantiyeye bağlıdır.", "WAREHOUSE_PROJECT_MISMATCH");
        }
    }

    private static decimal GetWarehouseBalance(IEnumerable<StockMovement> movements, int materialId, int warehouseId)
    {
        decimal balance = 0;
        foreach (var movement in movements.Where(item => item.MaterialId == materialId))
        {
            if (movement.WarehouseId == warehouseId)
            {
                balance += movement.MovementType switch
                {
                    StockMovementType.Giris or StockMovementType.Iade => movement.Quantity,
                    StockMovementType.Cikis or StockMovementType.Transfer => -movement.Quantity,
                    _ => 0m
                };
            }
            if (movement.MovementType == StockMovementType.Transfer && movement.DestinationWarehouseId == warehouseId)
            {
                balance += movement.Quantity;
            }
        }
        return balance;
    }

    private static StockMovementDto MapToDto(StockMovement movement)
    {
        return new StockMovementDto(
            movement.Id,
            movement.MovementType,
            movement.ProjectId,
            movement.Project?.Name,
            movement.WarehouseId,
            movement.Warehouse.Name,
            movement.DestinationWarehouseId,
            movement.DestinationWarehouse?.Name,
            movement.MaterialId,
            movement.Material.Name,
            movement.Material.Code,
            movement.Quantity,
            movement.UnitPrice,
            movement.TotalAmount,
            movement.MovementDate,
            movement.DocumentNumber,
            movement.Description);
    }
}
