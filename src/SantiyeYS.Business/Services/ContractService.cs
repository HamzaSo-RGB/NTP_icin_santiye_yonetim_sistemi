using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Taşeron sözleşmesi ve iş kalemleri CRUD servis sözleşmesi.
/// </summary>
public interface IContractService
{
    Task<IReadOnlyList<ContractDto>> GetContractsByProjectAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<ContractDto?> GetContractByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ContractSummaryDto> GetContractSummaryAsync(int contractId, CancellationToken cancellationToken = default);
    Task<ContractDto> CreateContractAsync(CreateContractDto dto, CancellationToken cancellationToken = default);
    Task<ContractDto> UpdateContractAsync(UpdateContractDto dto, CancellationToken cancellationToken = default);
    Task DeleteContractAsync(int id, CancellationToken cancellationToken = default);
    Task<ContractItemDto> AddContractItemAsync(int contractId, CreateContractItemDto dto, CancellationToken cancellationToken = default);
    Task<ContractItemDto> UpdateContractItemAsync(UpdateContractItemDto dto, CancellationToken cancellationToken = default);
    Task DeleteContractItemAsync(int itemId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Taşeron sözleşmesi ve iş kalemleri iş kuralları servisi.
/// </summary>
public class ContractService : IContractService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext? _sessionContext;
    private readonly IAuthorizationService? _authorizationService;

    public ContractService(
        IUnitOfWork unitOfWork,
        ISessionContext? sessionContext = null,
        IAuthorizationService? authorizationService = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext;
        _authorizationService = authorizationService;
    }

    public async Task<IReadOnlyList<ContractDto>> GetContractsByProjectAsync(int? projectId = null, CancellationToken cancellationToken = default)
    {
        var contracts = await _unitOfWork.Repository<Contract>().GetAsync(
            projectId.HasValue && projectId.Value > 0 ? c => c.ProjectId == projectId.Value : null,
            q => q.OrderByDescending(c => c.StartDate),
            cancellationToken,
            c => c.Project,
            c => c.Subcontractor,
            c => c.Items);

        return contracts.Select(MapToDto).ToList();
    }

    public async Task<ContractDto?> GetContractByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contracts = await _unitOfWork.Repository<Contract>().GetAsync(
            c => c.Id == id,
            null,
            cancellationToken,
            c => c.Project,
            c => c.Subcontractor,
            c => c.Items);

        var contract = contracts.FirstOrDefault();
        return contract == null ? null : MapToDto(contract);
    }

    public async Task<ContractSummaryDto> GetContractSummaryAsync(int contractId, CancellationToken cancellationToken = default)
    {
        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(contractId, cancellationToken);
        if (contract == null)
        {
            throw new BusinessException("Sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            p => p.ContractId == contractId,
            cancellationToken);

        decimal totalCertifiedGross = payments
            .Where(p => p.Status is ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi)
            .Sum(p => p.GrossAmount);

        decimal paidNet = payments
            .Where(p => p.Status == ProgressPaymentStatus.Odendi)
            .Sum(p => p.NetAmount);

        decimal pendingNet = payments
            .Where(p => p.Status is ProgressPaymentStatus.Taslak or ProgressPaymentStatus.Incelemede or ProgressPaymentStatus.Onaylandi)
            .Sum(p => p.NetAmount);

        decimal remaining = Math.Max(0m, contract.TotalAmount - totalCertifiedGross);
        decimal progressPct = contract.TotalAmount > 0
            ? Math.Round((totalCertifiedGross / contract.TotalAmount) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new ContractSummaryDto(
            contract.Id,
            contract.ContractNumber,
            contract.Title,
            contract.TotalAmount,
            totalCertifiedGross,
            remaining,
            progressPct,
            paidNet,
            pendingNet);
    }

    public async Task<ContractDto> CreateContractAsync(CreateContractDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateContractHeaderAsync(null, dto.ContractNumber, dto.Title, dto.StartDate, dto.EndDate, dto.RetentionRate, cancellationToken);

        if (dto.Items == null || dto.Items.Count == 0)
        {
            throw new BusinessException("Sözleşme en az bir iş kalemi içermelidir.", "CONTRACT_ITEMS_EMPTY");
        }

        var contract = new Contract
        {
            ProjectId = dto.ProjectId,
            SubcontractorId = dto.SubcontractorId,
            ContractNumber = dto.ContractNumber.Trim().ToUpperInvariant(),
            Title = dto.Title.Trim(),
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate.Date,
            Status = dto.Status,
            RetentionRate = dto.RetentionRate
        };

        decimal totalAmount = 0m;
        foreach (var itemDto in dto.Items)
        {
            ValidateItem(itemDto.PozNo, itemDto.Description, itemDto.Unit, itemDto.Quantity, itemDto.UnitPrice);
            decimal lineTotal = Math.Round(itemDto.Quantity * itemDto.UnitPrice, 2, MidpointRounding.AwayFromZero);
            totalAmount += lineTotal;

            contract.Items.Add(new ContractItem
            {
                PozNo = itemDto.PozNo.Trim(),
                Description = itemDto.Description.Trim(),
                Unit = itemDto.Unit.Trim(),
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                TotalPrice = lineTotal
            });
        }

        contract.TotalAmount = totalAmount;

        await _unitOfWork.Repository<Contract>().AddAsync(contract, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetContractByIdAsync(contract.Id, cancellationToken) ?? MapToDto(contract);
    }

    public async Task<ContractDto> UpdateContractAsync(UpdateContractDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(dto.Id, cancellationToken);
        if (contract == null)
        {
            throw new BusinessException("Güncellenmek istenen sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        await ValidateContractHeaderAsync(dto.Id, dto.ContractNumber, dto.Title, dto.StartDate, dto.EndDate, dto.RetentionRate, cancellationToken);

        contract.ContractNumber = dto.ContractNumber.Trim().ToUpperInvariant();
        contract.Title = dto.Title.Trim();
        contract.StartDate = dto.StartDate.Date;
        contract.EndDate = dto.EndDate.Date;
        contract.Status = dto.Status;
        contract.RetentionRate = dto.RetentionRate;

        _unitOfWork.Repository<Contract>().Update(contract);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetContractByIdAsync(contract.Id, cancellationToken) ?? MapToDto(contract);
    }

    public async Task DeleteContractAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(id, cancellationToken);
        if (contract == null)
        {
            throw new BusinessException("Silinmek istenen sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        bool hasPayments = await _unitOfWork.Repository<ProgressPayment>().AnyAsync(p => p.ContractId == id, cancellationToken);
        if (hasPayments)
        {
            throw new BusinessException("Hakediş kaydı bulunan sözleşme silinemez.", "CONTRACT_HAS_PAYMENTS");
        }

        _unitOfWork.Repository<Contract>().Delete(contract);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<ContractItemDto> AddContractItemAsync(int contractId, CreateContractItemDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(contractId, cancellationToken);
        if (contract == null)
        {
            throw new BusinessException("Sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        ValidateItem(dto.PozNo, dto.Description, dto.Unit, dto.Quantity, dto.UnitPrice);
        decimal lineTotal = Math.Round(dto.Quantity * dto.UnitPrice, 2, MidpointRounding.AwayFromZero);

        var item = new ContractItem
        {
            ContractId = contractId,
            PozNo = dto.PozNo.Trim(),
            Description = dto.Description.Trim(),
            Unit = dto.Unit.Trim(),
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalPrice = lineTotal
        };

        await _unitOfWork.Repository<ContractItem>().AddAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await RecalculateContractTotalAsync(contractId, cancellationToken);

        return new ContractItemDto(item.Id, item.ContractId, item.PozNo, item.Description, item.Unit, item.Quantity, item.UnitPrice, item.TotalPrice);
    }

    public async Task<ContractItemDto> UpdateContractItemAsync(UpdateContractItemDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var item = await _unitOfWork.Repository<ContractItem>().GetByIdAsync(dto.Id, cancellationToken);
        if (item == null)
        {
            throw new BusinessException("Güncellenmek istenen sözleşme kalemi bulunamadı.", "CONTRACT_ITEM_NOT_FOUND");
        }

        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(item.ContractId, cancellationToken);
        if (contract == null)
        {
            throw new BusinessException("Bağlı sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        ValidateItem(dto.PozNo, dto.Description, dto.Unit, dto.Quantity, dto.UnitPrice);

        if (contract.Status == ContractStatus.Yururlukte && dto.UnitPrice != item.UnitPrice)
        {
            bool hasApprovedPayment = await _unitOfWork.Repository<ProgressPayment>().AnyAsync(
                p => p.ContractId == contract.Id && (p.Status == ProgressPaymentStatus.Onaylandi || p.Status == ProgressPaymentStatus.Odendi),
                cancellationToken);
            if (hasApprovedPayment)
            {
                throw new BusinessException("Onaylı hakedişi bulunan aktif sözleşmenin kalem birim fiyatı değiştirilemez.", "CONTRACT_ITEM_PRICE_LOCKED");
            }
        }

        item.PozNo = dto.PozNo.Trim();
        item.Description = dto.Description.Trim();
        item.Unit = dto.Unit.Trim();
        item.Quantity = dto.Quantity;
        item.UnitPrice = dto.UnitPrice;
        item.TotalPrice = Math.Round(dto.Quantity * dto.UnitPrice, 2, MidpointRounding.AwayFromZero);

        _unitOfWork.Repository<ContractItem>().Update(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await RecalculateContractTotalAsync(contract.Id, cancellationToken);

        return new ContractItemDto(item.Id, item.ContractId, item.PozNo, item.Description, item.Unit, item.Quantity, item.UnitPrice, item.TotalPrice);
    }

    public async Task DeleteContractItemAsync(int itemId, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var item = await _unitOfWork.Repository<ContractItem>().GetByIdAsync(itemId, cancellationToken);
        if (item == null)
        {
            throw new BusinessException("Silinmek istenen sözleşme kalemi bulunamadı.", "CONTRACT_ITEM_NOT_FOUND");
        }

        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(item.ContractId, cancellationToken);
        if (contract != null && contract.Status == ContractStatus.Yururlukte)
        {
            bool hasApprovedPayment = await _unitOfWork.Repository<ProgressPayment>().AnyAsync(
                p => p.ContractId == contract.Id && (p.Status == ProgressPaymentStatus.Onaylandi || p.Status == ProgressPaymentStatus.Odendi),
                cancellationToken);
            if (hasApprovedPayment)
            {
                throw new BusinessException("Onaylı hakedişi bulunan aktif sözleşmenin kalemi silinemez.", "CONTRACT_ITEM_LOCKED");
            }
        }

        _unitOfWork.Repository<ContractItem>().Delete(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await RecalculateContractTotalAsync(item.ContractId, cancellationToken);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext?.CurrentRole is { } role &&
            _authorizationService != null &&
            !_authorizationService.CanManageSubcontractorsAndContracts(role))
        {
            throw new BusinessException("Sözleşme yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private async Task RecalculateContractTotalAsync(int contractId, CancellationToken cancellationToken)
    {
        var contract = await _unitOfWork.Repository<Contract>().GetByIdAsync(contractId, cancellationToken);
        if (contract == null) return;

        var items = await _unitOfWork.Repository<ContractItem>().GetAsync(i => i.ContractId == contractId, cancellationToken);
        contract.TotalAmount = items.Sum(i => i.TotalPrice);
        _unitOfWork.Repository<Contract>().Update(contract);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateContractHeaderAsync(
        int? excludeId,
        string contractNumber,
        string title,
        DateTime startDate,
        DateTime endDate,
        decimal retentionRate,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(contractNumber))
            throw new BusinessException("Sözleşme numarası zorunludur.", "CONTRACT_NUMBER_EMPTY");

        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessException("Sözleşme başlığı zorunludur.", "CONTRACT_TITLE_EMPTY");

        if (endDate.Date < startDate.Date)
            throw new BusinessException("Sözleşme bitiş tarihi başlangıç tarihinden önce olamaz.", "CONTRACT_DATE_INVALID");

        if (retentionRate < 0 || retentionRate > 100)
            throw new BusinessException("Teminat kesinti oranı 0 ile 100 arasında olmalıdır.", "CONTRACT_RETENTION_INVALID");

        string normalizedNo = contractNumber.Trim().ToUpperInvariant();
        bool exists = await _unitOfWork.Repository<Contract>().AnyAsync(
            c => c.ContractNumber == normalizedNo && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);
        if (exists)
            throw new BusinessException($"'{normalizedNo}' numaralı sözleşme zaten mevcut.", "CONTRACT_NUMBER_DUPLICATE");
    }

    private static void ValidateItem(string pozNo, string description, string unit, decimal quantity, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(pozNo) || string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(unit))
            throw new BusinessException("Sözleşme kalemi poz no, tanım ve birimi zorunludur.", "CONTRACT_ITEM_FIELDS_EMPTY");

        if (quantity <= 0)
            throw new BusinessException("Sözleşme kalemi miktarı sıfırdan büyük olmalıdır.", "CONTRACT_ITEM_QTY_INVALID");

        if (unitPrice <= 0)
            throw new BusinessException("Sözleşme kalemi birim fiyatı sıfırdan büyük olmalıdır.", "CONTRACT_ITEM_PRICE_INVALID");
    }

    private static ContractDto MapToDto(Contract c)
    {
        var items = (c.Items ?? Enumerable.Empty<ContractItem>())
            .Where(i => !i.IsDeleted)
            .Select(i => new ContractItemDto(i.Id, i.ContractId, i.PozNo, i.Description, i.Unit, i.Quantity, i.UnitPrice, i.TotalPrice))
            .ToList();

        return new ContractDto(
            c.Id,
            c.ProjectId,
            c.Project?.Name ?? string.Empty,
            c.SubcontractorId,
            c.Subcontractor?.CompanyName ?? string.Empty,
            c.ContractNumber,
            c.Title,
            c.TotalAmount,
            c.StartDate,
            c.EndDate,
            c.Status,
            c.RetentionRate,
            items);
    }
}
