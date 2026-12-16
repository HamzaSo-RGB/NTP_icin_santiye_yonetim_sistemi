using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.DTOs;

public record SubcontractorDto(
    int Id,
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxOffice,
    string? TaxNumber,
    string TradeCategory,
    string? Address,
    bool IsActive
);

public record CreateSubcontractorDto(
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxOffice,
    string TaxNumber,
    string TradeCategory,
    string? Address
);

public record UpdateSubcontractorDto(
    int Id,
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxOffice,
    string TaxNumber,
    string TradeCategory,
    string? Address,
    bool IsActive
);

public record ContractItemDto(
    int Id,
    int ContractId,
    string PozNo,
    string Description,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record CreateContractItemDto(
    string PozNo,
    string Description,
    string Unit,
    decimal Quantity,
    decimal UnitPrice
);

public record UpdateContractItemDto(
    int Id,
    string PozNo,
    string Description,
    string Unit,
    decimal Quantity,
    decimal UnitPrice
);

public record ContractDto(
    int Id,
    int ProjectId,
    string ProjectName,
    int SubcontractorId,
    string SubcontractorName,
    string ContractNumber,
    string Title,
    decimal TotalAmount,
    DateTime StartDate,
    DateTime EndDate,
    ContractStatus Status,
    decimal RetentionRate,
    IReadOnlyList<ContractItemDto> Items
);

public record CreateContractDto(
    int ProjectId,
    int SubcontractorId,
    string ContractNumber,
    string Title,
    DateTime StartDate,
    DateTime EndDate,
    ContractStatus Status,
    decimal RetentionRate,
    IReadOnlyList<CreateContractItemDto> Items
);

public record UpdateContractDto(
    int Id,
    string ContractNumber,
    string Title,
    DateTime StartDate,
    DateTime EndDate,
    ContractStatus Status,
    decimal RetentionRate
);

public record ContractSummaryDto(
    int ContractId,
    string ContractNumber,
    string Title,
    decimal ContractAmount,
    decimal TotalCertifiedGross,
    decimal RemainingAmount,
    decimal ProgressPercentage,
    decimal PaidNetAmount,
    decimal PendingNetAmount
);

public record ProgressPaymentItemDto(
    int Id,
    int? ContractItemId,
    string? PozNo,
    string Description,
    string Unit,
    decimal PreviousCumulativeQuantity,
    decimal CumulativeQuantity,
    decimal CurrentPeriodQuantity,
    decimal UnitPrice,
    decimal TotalPrice
);

public record CreateProgressPaymentItemDto(
    int ContractItemId,
    decimal CumulativeQuantity
);

public record DeductionBreakdownDto(
    string RuleName,
    decimal Amount
);

public record ProgressPaymentDto(
    int Id,
    int ProjectId,
    int SubcontractorId,
    string SubcontractorName,
    int ContractId,
    string ContractNumber,
    int PaymentNumber,
    string Period,
    decimal GrossAmount,
    decimal TotalDeductions,
    decimal VatRate,
    decimal VatAmount,
    decimal NetAmount,
    decimal AdvanceDeduction,
    decimal WithholdingRate,
    ProgressPaymentStatus Status,
    IReadOnlyList<ProgressPaymentItemDto> Items,
    IReadOnlyList<DeductionBreakdownDto> Deductions
);

public record CreateProgressPaymentDto(
    int ContractId,
    string Period,
    decimal AdvanceDeduction,
    decimal WithholdingRate,
    decimal VatRate,
    IReadOnlyList<CreateProgressPaymentItemDto> Items
);

public record UpdateProgressPaymentDto(
    int Id,
    string Period,
    decimal AdvanceDeduction,
    decimal WithholdingRate,
    decimal VatRate,
    IReadOnlyList<CreateProgressPaymentItemDto> Items
);
