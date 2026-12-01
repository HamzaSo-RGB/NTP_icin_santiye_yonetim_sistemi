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
}

public interface IStockService
{
    Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<StockMovementDto> RecordMovementAsync(CreateStockMovementDto dto, CancellationToken cancellationToken = default);
}

public class MaterialService : IMaterialService
{
    private readonly IUnitOfWork _unitOfWork;

    public MaterialService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<IReadOnlyList<MaterialDto>> GetAllMaterialsAsync(CancellationToken cancellationToken = default)
    {
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            null,
            q => q.OrderBy(m => m.Name),
            cancellationToken,
            m => m.StockMovements);

        return materials.Select(m =>
        {
            var inQuantity = m.StockMovements.Where(sm => sm.MovementType == StockMovementType.Giris).Sum(sm => sm.Quantity);
            var outQuantity = m.StockMovements.Where(sm => sm.MovementType == StockMovementType.Cikis).Sum(sm => sm.Quantity);
            var currentStock = inQuantity - outQuantity;

            return new MaterialDto(
                m.Id,
                m.Code,
                m.Name,
                m.Category,
                m.Unit,
                m.MinimumStockLevel,
                m.UnitPrice,
                currentStock
            );
        }).ToList();
    }

    public async Task<MaterialDto?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            m => m.Id == id,
            null,
            cancellationToken,
            m => m.StockMovements);

        var m = materials.FirstOrDefault();
        if (m == null) return null;

        var inQuantity = m.StockMovements.Where(sm => sm.MovementType == StockMovementType.Giris).Sum(sm => sm.Quantity);
        var outQuantity = m.StockMovements.Where(sm => sm.MovementType == StockMovementType.Cikis).Sum(sm => sm.Quantity);
        var currentStock = inQuantity - outQuantity;

        return new MaterialDto(
            m.Id,
            m.Code,
            m.Name,
            m.Category,
            m.Unit,
            m.MinimumStockLevel,
            m.UnitPrice,
            currentStock
        );
    }

    public async Task<MaterialDto> CreateMaterialAsync(CreateMaterialDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BusinessException("Malzeme adı zorunludur.", "MATERIAL_NAME_EMPTY");

        if (string.IsNullOrWhiteSpace(dto.Code))
            throw new BusinessException("Malzeme kodu zorunludur.", "MATERIAL_CODE_EMPTY");

        bool codeExists = await _unitOfWork.Repository<Material>().AnyAsync(m => m.Code == dto.Code.Trim(), cancellationToken);
        if (codeExists)
            throw new BusinessException($"'{dto.Code}' koduna sahip malzeme kartı zaten mevcut.", "MATERIAL_CODE_DUPLICATE");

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

        return new MaterialDto(
            material.Id,
            material.Code,
            material.Name,
            material.Category,
            material.Unit,
            material.MinimumStockLevel,
            material.UnitPrice,
            0
        );
    }
}

public class StockService : IStockService
{
    private readonly IUnitOfWork _unitOfWork;

    public StockService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetStockMovementsAsync(int? projectId = null, CancellationToken cancellationToken = default)
    {
        var movements = await _unitOfWork.Repository<StockMovement>().GetAsync(
            projectId.HasValue ? sm => sm.ProjectId == projectId.Value : null,
            q => q.OrderByDescending(sm => sm.MovementDate),
            cancellationToken,
            sm => sm.Project!,
            sm => sm.Warehouse,
            sm => sm.Material);

        return movements.Select(sm => new StockMovementDto(
            sm.Id,
            sm.MovementType,
            sm.ProjectId,
            sm.Project?.Name,
            sm.WarehouseId,
            sm.Warehouse.Name,
            sm.MaterialId,
            sm.Material.Name,
            sm.Material.Code,
            sm.Quantity,
            sm.UnitPrice,
            sm.TotalAmount,
            sm.MovementDate,
            sm.DocumentNumber,
            sm.Description
        )).ToList();
    }

    public async Task<StockMovementDto> RecordMovementAsync(CreateStockMovementDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Quantity <= 0)
            throw new BusinessException("Stok hareket miktarı sıfırdan büyük olmalıdır.", "STOCK_QTY_INVALID");

        var material = await _unitOfWork.Repository<Material>().GetByIdAsync(dto.MaterialId, cancellationToken);
        if (material == null)
            throw new BusinessException("İşlem yapılacak malzeme bulunamadı.", "MATERIAL_NOT_FOUND");

        var warehouse = await _unitOfWork.Repository<Warehouse>().GetByIdAsync(dto.WarehouseId, cancellationToken);
        if (warehouse == null)
            throw new BusinessException("Seçilen depo bulunamadı.", "WAREHOUSE_NOT_FOUND");

        // Çıkış yapılıyorsa stok kontrolü
        if (dto.MovementType == StockMovementType.Cikis)
        {
            var existingMovements = await _unitOfWork.Repository<StockMovement>().GetAsync(
                sm => sm.MaterialId == dto.MaterialId && sm.WarehouseId == dto.WarehouseId,
                null,
                cancellationToken);

            var inQty = existingMovements.Where(sm => sm.MovementType == StockMovementType.Giris).Sum(sm => sm.Quantity);
            var outQty = existingMovements.Where(sm => sm.MovementType == StockMovementType.Cikis).Sum(sm => sm.Quantity);
            var availableQty = inQty - outQty;

            if (dto.Quantity > availableQty)
            {
                throw new BusinessException($"Yetersiz stok! Mevcut stok: {availableQty} {material.Unit}, Çıkış istenen: {dto.Quantity} {material.Unit}.", "STOCK_INSUFFICIENT");
            }
        }

        var movement = new StockMovement
        {
            MovementType = dto.MovementType,
            ProjectId = dto.ProjectId,
            WarehouseId = dto.WarehouseId,
            DestinationWarehouseId = dto.DestinationWarehouseId,
            MaterialId = dto.MaterialId,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice > 0 ? dto.UnitPrice : material.UnitPrice,
            TotalAmount = dto.Quantity * (dto.UnitPrice > 0 ? dto.UnitPrice : material.UnitPrice),
            MovementDate = DateTime.UtcNow,
            DocumentNumber = dto.DocumentNumber?.Trim(),
            Description = dto.Description?.Trim()
        };

        await _unitOfWork.Repository<StockMovement>().AddAsync(movement, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new StockMovementDto(
            movement.Id,
            movement.MovementType,
            movement.ProjectId,
            null,
            warehouse.Id,
            warehouse.Name,
            material.Id,
            material.Name,
            material.Code,
            movement.Quantity,
            movement.UnitPrice,
            movement.TotalAmount,
            movement.MovementDate,
            movement.DocumentNumber,
            movement.Description
        );
    }
}
