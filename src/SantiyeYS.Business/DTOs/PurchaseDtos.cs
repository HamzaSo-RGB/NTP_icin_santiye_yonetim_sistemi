using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.DTOs;

public record SupplierDto(
    int Id,
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxNumber,
    string? TaxOffice,
    string? Address
);

public record CreateSupplierDto(
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxNumber,
    string? TaxOffice,
    string? Address
);

public record UpdateSupplierDto(
    int Id,
    string CompanyName,
    string ContactPerson,
    string PhoneNumber,
    string? Email,
    string? TaxNumber,
    string? TaxOffice,
    string? Address
);

public record PurchaseRequestItemInputDto(
    int MaterialId,
    decimal Quantity,
    string? Description
);

public record CreatePurchaseRequestDto(
    int ProjectId,
    DateTime? RequiredDate,
    string? Description,
    IReadOnlyList<PurchaseRequestItemInputDto> Items
);

public record PurchaseRequestItemDto(
    int Id,
    int MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal RequestedQuantity,
    string Unit,
    string? Description
);

public record PurchaseRequestDto(
    int Id,
    string RequestNumber,
    int ProjectId,
    string ProjectName,
    int RequestedByUserId,
    string RequestedByUserName,
    DateTime RequestDate,
    DateTime? RequiredDate,
    PurchaseRequestStatus Status,
    string? Description,
    IReadOnlyList<PurchaseRequestItemDto> Items)
{
    public string ItemsSummary => string.Join(", ", Items.Select(item => $"{item.MaterialName} ({item.RequestedQuantity:N2} {item.Unit})"));
}

public record CreatePurchaseOrderDto(
    int PurchaseRequestId,
    int SupplierId,
    DateTime? ExpectedDeliveryDate,
    string? DeliveryAddress
);

public record PurchaseOrderItemDto(
    int Id,
    int MaterialId,
    string MaterialCode,
    string MaterialName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal DeliveredQuantity,
    decimal RemainingQuantity
);

public record PurchaseOrderDto(
    int Id,
    string OrderNumber,
    int PurchaseRequestId,
    string RequestNumber,
    int ProjectId,
    string ProjectName,
    int SupplierId,
    string SupplierName,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    decimal TotalAmount,
    PurchaseOrderStatus Status,
    string? DeliveryAddress,
    IReadOnlyList<PurchaseOrderItemDto> Items
);

public record PurchaseDeliveryItemDto(
    int PurchaseOrderItemId,
    decimal Quantity
);

public record ReceivePurchaseDeliveryDto(
    int PurchaseOrderId,
    int WarehouseId,
    string? DocumentNumber,
    string? Description,
    IReadOnlyList<PurchaseDeliveryItemDto> Items
);
