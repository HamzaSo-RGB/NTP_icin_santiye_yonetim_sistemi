using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Taşeron hakediş belgeleme, kümülatif metraj, kesinti ve durum akışı servis sözleşmesi.
/// </summary>
public interface IProgressPaymentService
{
    Task<IReadOnlyList<ProgressPaymentDto>> GetPaymentsByContractAsync(int contractId, CancellationToken cancellationToken = default);
    Task<ProgressPaymentDto?> GetPaymentByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProgressPaymentDto> CreatePaymentAsync(CreateProgressPaymentDto dto, CancellationToken cancellationToken = default);
    Task<ProgressPaymentDto> UpdatePaymentAsync(UpdateProgressPaymentDto dto, CancellationToken cancellationToken = default);
    Task<ProgressPaymentDto> ChangeStatusAsync(int id, ProgressPaymentStatus newStatus, CancellationToken cancellationToken = default);
    Task DeletePaymentAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Kümülatif metraj, strateji tabanlı kesintiler ve durum akışı kurallarını uygulayan hakediş servisi.
/// </summary>
public class ProgressPaymentService : IProgressPaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;
    private readonly IReadOnlyList<IDeductionRule> _deductionRules;

    public ProgressPaymentService(
        IUnitOfWork unitOfWork,
        ISessionContext sessionContext,
        IAuthorizationService authorizationService,
        IEnumerable<IDeductionRule>? deductionRules = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
        _deductionRules = (deductionRules?.ToList() is { Count: > 0 } list)
            ? list
            : new List<IDeductionRule>
            {
                new RetentionDeductionRule(),
                new AdvanceDeductionRule(),
                new StampTaxDeductionRule(),
                new WithholdingTaxDeductionRule()
            };
    }

    public async Task<IReadOnlyList<ProgressPaymentDto>> GetPaymentsByContractAsync(int contractId, CancellationToken cancellationToken = default)
    {
        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            p => p.ContractId == contractId,
            q => q.OrderBy(p => p.PaymentNumber),
            cancellationToken,
            p => p.Subcontractor,
            p => p.Contract,
            p => p.Items);

        return payments.Select(MapToDto).ToList();
    }

    public async Task<ProgressPaymentDto?> GetPaymentByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var payments = await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            p => p.Id == id,
            null,
            cancellationToken,
            p => p.Subcontractor,
            p => p.Contract,
            p => p.Items);

        var payment = payments.FirstOrDefault();
        return payment == null ? null : MapToDto(payment);
    }

    public async Task<ProgressPaymentDto> CreatePaymentAsync(CreateProgressPaymentDto dto, CancellationToken cancellationToken = default)
    {
        EnsureCreateOrEditPermission();

        if (string.IsNullOrWhiteSpace(dto.Period))
        {
            throw new BusinessException("Hakediş dönemi zorunludur.", "PAYMENT_PERIOD_EMPTY");
        }

        var contracts = await _unitOfWork.Repository<Contract>().GetAsync(
            c => c.Id == dto.ContractId,
            null,
            cancellationToken,
            c => c.Items);
        var contract = contracts.FirstOrDefault();
        if (contract == null)
        {
            throw new BusinessException("Sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");
        }

        if (contract.Status is ContractStatus.Tamamlandi or ContractStatus.Feshedildi)
        {
            throw new BusinessException("Tamamlanmış veya feshedilmiş sözleşmeye yeni hakediş açılamaz.", "PAYMENT_CONTRACT_CLOSED");
        }

        var existingPayments = (await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            p => p.ContractId == dto.ContractId,
            q => q.OrderBy(p => p.PaymentNumber),
            cancellationToken,
            p => p.Items)).ToList();

        int nextPaymentNumber = existingPayments.Count > 0 ? existingPayments.Max(p => p.PaymentNumber) + 1 : 1;
        var prevCumulativeMap = BuildPreviousCumulativeMap(existingPayments, excludePaymentId: null);

        var payment = new ProgressPayment
        {
            ProjectId = contract.ProjectId,
            SubcontractorId = contract.SubcontractorId,
            ContractId = contract.Id,
            PaymentNumber = nextPaymentNumber,
            Period = dto.Period.Trim(),
            AdvanceDeduction = dto.AdvanceDeduction,
            WithholdingRate = dto.WithholdingRate,
            VatRate = dto.VatRate >= 0 ? dto.VatRate : ProgressPaymentRates.DefaultVatRate,
            Status = ProgressPaymentStatus.Taslak
        };

        PopulateItemsAndTotals(payment, contract, dto.Items, prevCumulativeMap);

        await _unitOfWork.Repository<ProgressPayment>().AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetPaymentByIdAsync(payment.Id, cancellationToken) ?? MapToDto(payment);
    }

    public async Task<ProgressPaymentDto> UpdatePaymentAsync(UpdateProgressPaymentDto dto, CancellationToken cancellationToken = default)
    {
        EnsureCreateOrEditPermission();

        var payment = await _unitOfWork.Repository<ProgressPayment>().GetByIdAsync(dto.Id, cancellationToken);
        if (payment == null)
        {
            throw new BusinessException("Güncellenmek istenen hakediş bulunamadı.", "PAYMENT_NOT_FOUND");
        }

        if (payment.Status is ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi)
        {
            throw new BusinessException("Onaylanmış veya ödenmiş hakediş değiştirilemez.", "PAYMENT_LOCKED");
        }

        var contracts = await _unitOfWork.Repository<Contract>().GetAsync(
            c => c.Id == payment.ContractId,
            null,
            cancellationToken,
            c => c.Items);
        var contract = contracts.FirstOrDefault()
            ?? throw new BusinessException("Bağlı sözleşme bulunamadı.", "CONTRACT_NOT_FOUND");

        var existingPayments = (await _unitOfWork.Repository<ProgressPayment>().GetAsync(
            p => p.ContractId == contract.Id,
            null,
            cancellationToken,
            p => p.Items)).ToList();

        var prevCumulativeMap = BuildPreviousCumulativeMap(existingPayments, excludePaymentId: payment.Id);

        var oldItems = await _unitOfWork.Repository<ProgressPaymentItem>().GetAsync(i => i.ProgressPaymentId == payment.Id, cancellationToken);
        foreach (var oldItem in oldItems)
        {
            _unitOfWork.Repository<ProgressPaymentItem>().Delete(oldItem);
        }

        payment.Period = dto.Period.Trim();
        payment.AdvanceDeduction = dto.AdvanceDeduction;
        payment.WithholdingRate = dto.WithholdingRate;
        payment.VatRate = dto.VatRate >= 0 ? dto.VatRate : ProgressPaymentRates.DefaultVatRate;
        payment.Items.Clear();

        PopulateItemsAndTotals(payment, contract, dto.Items, prevCumulativeMap);

        _unitOfWork.Repository<ProgressPayment>().Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetPaymentByIdAsync(payment.Id, cancellationToken) ?? MapToDto(payment);
    }

    public async Task<ProgressPaymentDto> ChangeStatusAsync(int id, ProgressPaymentStatus newStatus, CancellationToken cancellationToken = default)
    {
        var payment = await _unitOfWork.Repository<ProgressPayment>().GetByIdAsync(id, cancellationToken);
        if (payment == null)
        {
            throw new BusinessException("Hakediş kaydı bulunamadı.", "PAYMENT_NOT_FOUND");
        }

        bool isValidTransition = (payment.Status, newStatus) switch
        {
            (ProgressPaymentStatus.Taslak, ProgressPaymentStatus.Incelemede) => true,
            (ProgressPaymentStatus.Incelemede, ProgressPaymentStatus.Taslak) => true,
            (ProgressPaymentStatus.Incelemede, ProgressPaymentStatus.Onaylandi) => true,
            (ProgressPaymentStatus.Onaylandi, ProgressPaymentStatus.Odendi) => true,
            _ => false
        };

        if (!isValidTransition)
        {
            throw new BusinessException($"Geçersiz durum geçişi: {payment.Status} -> {newStatus}.", "PAYMENT_INVALID_STATUS_TRANSITION");
        }

        if (newStatus is ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi)
        {
            EnsureApproveOrPayPermission();
        }
        else
        {
            EnsureCreateOrEditPermission();
        }

        payment.Status = newStatus;
        _unitOfWork.Repository<ProgressPayment>().Update(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetPaymentByIdAsync(payment.Id, cancellationToken) ?? MapToDto(payment);
    }

    public async Task DeletePaymentAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureCreateOrEditPermission();

        var payment = await _unitOfWork.Repository<ProgressPayment>().GetByIdAsync(id, cancellationToken);
        if (payment == null)
        {
            throw new BusinessException("Silinmek istenen hakediş bulunamadı.", "PAYMENT_NOT_FOUND");
        }

        if (payment.Status is ProgressPaymentStatus.Onaylandi or ProgressPaymentStatus.Odendi)
        {
            throw new BusinessException("Onaylanmış veya ödenmiş hakediş silinemez.", "PAYMENT_LOCKED");
        }

        _unitOfWork.Repository<ProgressPayment>().Delete(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void PopulateItemsAndTotals(
        ProgressPayment payment,
        Contract contract,
        IReadOnlyList<CreateProgressPaymentItemDto> itemDtos,
        Dictionary<int, decimal> prevCumulativeMap)
    {
        if (itemDtos == null || itemDtos.Count == 0)
        {
            throw new BusinessException("Hakediş en az bir metraj kalemi içermelidir.", "PAYMENT_ITEMS_EMPTY");
        }

        var contractItemMap = contract.Items.Where(i => !i.IsDeleted).ToDictionary(i => i.Id);
        decimal grossAmount = 0m;

        foreach (var dtoItem in itemDtos)
        {
            if (!contractItemMap.TryGetValue(dtoItem.ContractItemId, out var contractItem))
            {
                throw new BusinessException("Seçilen iş kalemi bu sözleşmeye ait değil.", "PAYMENT_ITEM_NOT_IN_CONTRACT");
            }

            decimal prevCum = prevCumulativeMap.TryGetValue(contractItem.Id, out var prev) ? prev : 0m;

            if (dtoItem.CumulativeQuantity < prevCum)
            {
                throw new BusinessException(
                    $"'{contractItem.PozNo}' kalemi için kümülatif metraj ({dtoItem.CumulativeQuantity}), önceki onaylı hakedişin kümülatifinden ({prevCum}) küçük olamaz.",
                    "PAYMENT_CUMULATIVE_DECREASE");
            }

            if (dtoItem.CumulativeQuantity > contractItem.Quantity)
            {
                throw new BusinessException(
                    $"'{contractItem.PozNo}' kalemi için kümülatif metraj ({dtoItem.CumulativeQuantity}), sözleşme miktarını ({contractItem.Quantity}) aşamaz.",
                    "PAYMENT_CUMULATIVE_EXCEEDS_CONTRACT");
            }

            decimal currentQty = dtoItem.CumulativeQuantity - prevCum;
            decimal lineTotal = ProgressPaymentRates.RoundCurrency(currentQty * contractItem.UnitPrice);
            grossAmount += lineTotal;

            payment.Items.Add(new ProgressPaymentItem
            {
                ContractItemId = contractItem.Id,
                PozNo = contractItem.PozNo,
                Description = contractItem.Description,
                Unit = contractItem.Unit,
                PreviousCumulativeQuantity = prevCum,
                CumulativeQuantity = dtoItem.CumulativeQuantity,
                Quantity = currentQty,
                UnitPrice = contractItem.UnitPrice,
                TotalPrice = lineTotal
            });
        }

        payment.GrossAmount = ProgressPaymentRates.RoundCurrency(grossAmount);

        var ctx = new DeductionContext(
            payment.GrossAmount,
            contract.RetentionRate,
            payment.AdvanceDeduction,
            payment.WithholdingRate);

        decimal totalDeductions = _deductionRules.Sum(r => r.Calculate(ctx));
        payment.TotalDeductions = ProgressPaymentRates.RoundCurrency(totalDeductions);
        payment.VatAmount = ProgressPaymentRates.RoundCurrency(payment.GrossAmount * (payment.VatRate / 100m));
        payment.NetAmount = ProgressPaymentRates.RoundCurrency(payment.GrossAmount - payment.TotalDeductions + payment.VatAmount);
    }

    private static Dictionary<int, decimal> BuildPreviousCumulativeMap(List<ProgressPayment> existingPayments, int? excludePaymentId)
    {
        var map = new Dictionary<int, decimal>();
        var approved = existingPayments
            .Where(p => (!excludePaymentId.HasValue || p.Id != excludePaymentId.Value) &&
                        (p.Status == ProgressPaymentStatus.Onaylandi || p.Status == ProgressPaymentStatus.Odendi))
            .OrderBy(p => p.PaymentNumber);

        foreach (var p in approved)
        {
            foreach (var item in p.Items.Where(i => !i.IsDeleted && i.ContractItemId.HasValue))
            {
                int key = item.ContractItemId!.Value;
                if (!map.TryGetValue(key, out var currentMax) || item.CumulativeQuantity > currentMax)
                {
                    map[key] = item.CumulativeQuantity;
                }
            }
        }
        return map;
    }

    private void EnsureCreateOrEditPermission()
    {
        if (_sessionContext.CurrentRole.HasValue && !_authorizationService.CanCreateOrEditProgressPayment(_sessionContext.CurrentRole.Value))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin, Proje Müdürü ve Şantiye Şefi hakediş düzenleyebilir.",
                "AUTH_FORBIDDEN");
        }
    }

    private void EnsureApproveOrPayPermission()
    {
        if (_sessionContext.CurrentRole.HasValue && !_authorizationService.CanApproveOrPayProgressPayment(_sessionContext.CurrentRole.Value))
        {
            throw new BusinessException(
                "Bu işlem için yetkiniz bulunmamaktadır. Yalnızca Admin ve Proje Müdürü hakediş onaylayabilir veya ödeme işaretleyebilir.",
                "AUTH_FORBIDDEN");
        }
    }

    private ProgressPaymentDto MapToDto(ProgressPayment p)
    {
        var items = (p.Items ?? Enumerable.Empty<ProgressPaymentItem>())
            .Where(i => !i.IsDeleted)
            .Select(i => new ProgressPaymentItemDto(
                i.Id,
                i.ContractItemId,
                i.PozNo,
                i.Description,
                i.Unit,
                i.PreviousCumulativeQuantity,
                i.CumulativeQuantity,
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice))
            .ToList();

        var ctx = new DeductionContext(
            p.GrossAmount,
            p.Contract?.RetentionRate ?? 0m,
            p.AdvanceDeduction,
            p.WithholdingRate);

        var deductions = _deductionRules
            .Select(r => new DeductionBreakdownDto(r.RuleName, r.Calculate(ctx)))
            .ToList();

        return new ProgressPaymentDto(
            p.Id,
            p.ProjectId,
            p.SubcontractorId,
            p.Subcontractor?.CompanyName ?? string.Empty,
            p.ContractId,
            p.Contract?.ContractNumber ?? string.Empty,
            p.PaymentNumber,
            p.Period,
            p.GrossAmount,
            p.TotalDeductions,
            p.VatRate,
            p.VatAmount,
            p.NetAmount,
            p.AdvanceDeduction,
            p.WithholdingRate,
            p.Status,
            items,
            deductions);
    }
}
