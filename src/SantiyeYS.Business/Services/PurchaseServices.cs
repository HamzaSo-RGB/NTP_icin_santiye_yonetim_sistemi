using System.Net.Mail;
using System.Text.RegularExpressions;
using SantiyeYS.Business.DTOs;
using SantiyeYS.Business.Exceptions;
using SantiyeYS.Business.Validators;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Core.Interfaces;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Tedarikçi kayıtlarını yönetme sözleşmesi.
/// </summary>
public interface ISupplierService
{
    Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateSupplierAsync(CreateSupplierDto dto, CancellationToken cancellationToken = default);
    Task<SupplierDto> UpdateSupplierAsync(UpdateSupplierDto dto, CancellationToken cancellationToken = default);
    Task DeleteSupplierAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Satın alma taleplerini ve onay akışını yönetme sözleşmesi.
/// </summary>
public interface IPurchaseRequestService
{
    Task<IReadOnlyList<PurchaseRequestDto>> GetRequestsAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<PurchaseRequestDto> CreateRequestAsync(CreatePurchaseRequestDto dto, CancellationToken cancellationToken = default);
    Task<PurchaseRequestDto> ChangeRequestStatusAsync(int id, PurchaseRequestStatus status, CancellationToken cancellationToken = default);
}

/// <summary>
/// Satın alma siparişlerini ve teslim alımlarını yönetme sözleşmesi.
/// </summary>
public interface IPurchaseOrderService
{
    Task<IReadOnlyList<PurchaseOrderDto>> GetOrdersAsync(int? projectId = null, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreateOrderFromRequestAsync(CreatePurchaseOrderDto dto, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> ChangeOrderStatusAsync(int id, PurchaseOrderStatus status, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> ReceiveDeliveryAsync(ReceivePurchaseDeliveryDto dto, CancellationToken cancellationToken = default);
}

/// <summary>
/// Tedarikçi doğrulama ve CRUD işlemlerini uygular.
/// </summary>
public sealed class SupplierService : ISupplierService
{
    private static readonly Regex PhoneRegex = new(@"^\+?[0-9()\-\s]{8,20}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public SupplierService(IUnitOfWork unitOfWork, ISessionContext sessionContext, IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliersAsync(CancellationToken cancellationToken = default)
    {
        var suppliers = await _unitOfWork.Repository<Supplier>().GetAsync(
            null,
            query => query.OrderBy(supplier => supplier.CompanyName),
            cancellationToken);
        return suppliers.Select(MapToDto).ToList();
    }

    public async Task<SupplierDto> CreateSupplierAsync(CreateSupplierDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        await ValidateAsync(dto.CompanyName, dto.ContactPerson, dto.PhoneNumber, dto.Email, dto.TaxNumber, null, cancellationToken);
        var supplier = new Supplier
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactPerson = dto.ContactPerson.Trim(),
            PhoneNumber = NormalizePhone(dto.PhoneNumber),
            Email = NormalizeOptional(dto.Email),
            TaxNumber = NormalizeOptional(dto.TaxNumber),
            TaxOffice = NormalizeOptional(dto.TaxOffice),
            Address = NormalizeOptional(dto.Address)
        };
        await _unitOfWork.Repository<Supplier>().AddAsync(supplier, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(supplier);
    }

    public async Task<SupplierDto> UpdateSupplierAsync(UpdateSupplierDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Supplier>();
        var supplier = await repository.GetByIdAsync(dto.Id, cancellationToken)
            ?? throw new BusinessException("Güncellenecek tedarikçi bulunamadı.", "SUPPLIER_NOT_FOUND");
        await ValidateAsync(dto.CompanyName, dto.ContactPerson, dto.PhoneNumber, dto.Email, dto.TaxNumber, dto.Id, cancellationToken);

        supplier.CompanyName = dto.CompanyName.Trim();
        supplier.ContactPerson = dto.ContactPerson.Trim();
        supplier.PhoneNumber = NormalizePhone(dto.PhoneNumber);
        supplier.Email = NormalizeOptional(dto.Email);
        supplier.TaxNumber = NormalizeOptional(dto.TaxNumber);
        supplier.TaxOffice = NormalizeOptional(dto.TaxOffice);
        supplier.Address = NormalizeOptional(dto.Address);
        repository.Update(supplier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(supplier);
    }

    public async Task DeleteSupplierAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<Supplier>();
        var supplier = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Silinmek istenen tedarikçi bulunamadı.", "SUPPLIER_NOT_FOUND");
        bool hasOrders = await _unitOfWork.Repository<PurchaseOrder>().AnyAsync(order => order.SupplierId == id, cancellationToken);
        if (hasOrders)
        {
            throw new BusinessException("Siparişi bulunan tedarikçi silinemez.", "SUPPLIER_IN_USE");
        }
        repository.Delete(supplier);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateAsync(
        string companyName,
        string contactPerson,
        string phoneNumber,
        string? email,
        string? taxNumber,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(companyName) || string.IsNullOrWhiteSpace(contactPerson))
        {
            throw new BusinessException("Tedarikçi unvanı ve yetkili kişi zorunludur.", "SUPPLIER_REQUIRED_FIELDS");
        }
        if (!PhoneRegex.IsMatch(phoneNumber.Trim()))
        {
            throw new BusinessException("Geçerli bir tedarikçi telefon numarası giriniz.", "SUPPLIER_PHONE_INVALID");
        }
        if (!string.IsNullOrWhiteSpace(email))
        {
            try
            {
                _ = new MailAddress(email.Trim());
            }
            catch (FormatException)
            {
                throw new BusinessException("Geçerli bir e-posta adresi giriniz.", "SUPPLIER_EMAIL_INVALID");
            }
        }
        if (!string.IsNullOrWhiteSpace(taxNumber) && !TurkishTaxNumberValidator.IsValid(taxNumber))
        {
            throw new BusinessException("Geçerli bir 10 haneli vergi kimlik numarası giriniz.", "SUPPLIER_TAX_INVALID");
        }
        if (!string.IsNullOrWhiteSpace(taxNumber))
        {
            string normalizedTaxNumber = taxNumber.Trim();
            bool taxNumberExists = await _unitOfWork.Repository<Supplier>().AnyAsync(
                supplier => supplier.TaxNumber == normalizedTaxNumber && (!excludeId.HasValue || supplier.Id != excludeId.Value),
                cancellationToken);
            if (taxNumberExists)
            {
                throw new BusinessException("Bu vergi numarası başka bir tedarikçiye kayıtlıdır.", "SUPPLIER_TAX_DUPLICATE");
            }
        }
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Tedarikçi yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    private static string NormalizePhone(string phoneNumber) => Regex.Replace(phoneNumber.Trim(), @"\s+", " ");
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static SupplierDto MapToDto(Supplier supplier) => new(
        supplier.Id,
        supplier.CompanyName,
        supplier.ContactPerson,
        supplier.PhoneNumber,
        supplier.Email,
        supplier.TaxNumber,
        supplier.TaxOffice,
        supplier.Address);
}

/// <summary>
/// Satın alma taleplerinde validasyon ve geçerli durum geçişlerini uygular.
/// </summary>
public sealed class PurchaseRequestService : IPurchaseRequestService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public PurchaseRequestService(IUnitOfWork unitOfWork, ISessionContext sessionContext, IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<PurchaseRequestDto>> GetRequestsAsync(
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(
            projectId.HasValue ? request => request.ProjectId == projectId.Value : null,
            query => query.OrderByDescending(request => request.RequestDate),
            cancellationToken,
            request => request.Project,
            request => request.RequestedByUser);
        if (requests.Count == 0)
        {
            return Array.Empty<PurchaseRequestDto>();
        }

        int[] requestIds = requests.Select(request => request.Id).ToArray();
        var items = await _unitOfWork.Repository<PurchaseRequestItem>().GetAsync(
            item => requestIds.Contains(item.PurchaseRequestId),
            null,
            cancellationToken,
            item => item.Material);
        var itemsByRequest = items.GroupBy(item => item.PurchaseRequestId).ToDictionary(group => group.Key, group => group.ToList());

        return requests.Select(request => new PurchaseRequestDto(
            request.Id,
            request.RequestNumber,
            request.ProjectId,
            request.Project.Name,
            request.RequestedByUserId,
            request.RequestedByUser.FullName,
            request.RequestDate,
            request.RequiredDate,
            request.Status,
            request.Description,
            itemsByRequest.TryGetValue(request.Id, out var requestItems)
                ? requestItems.Select(item => new PurchaseRequestItemDto(
                    item.Id,
                    item.MaterialId,
                    item.Material.Code,
                    item.Material.Name,
                    item.RequestedQuantity,
                    item.Unit,
                    item.Description)).ToList()
                : Array.Empty<PurchaseRequestItemDto>())).ToList();
    }

    public async Task<PurchaseRequestDto> CreateRequestAsync(CreatePurchaseRequestDto dto, CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        if (_sessionContext.CurrentUser is not { } user)
        {
            throw new BusinessException("Satın alma talebi oluşturmak için giriş yapınız.", "AUTH_REQUIRED");
        }
        if (dto.Items == null || dto.Items.Count == 0)
        {
            throw new BusinessException("Satın alma talebine en az bir malzeme ekleyiniz.", "PURCHASE_REQUEST_EMPTY");
        }
        var project = await _unitOfWork.Repository<Project>().GetByIdAsync(dto.ProjectId, cancellationToken)
            ?? throw new BusinessException("Talebin bağlı olduğu şantiye bulunamadı.", "PROJECT_NOT_FOUND");
        if (dto.RequiredDate.HasValue && dto.RequiredDate.Value.Date < DateTime.Today)
        {
            throw new BusinessException("İhtiyaç tarihi geçmiş bir tarih olamaz.", "PURCHASE_REQUEST_DATE_INVALID");
        }

        var materials = await GetAndValidateMaterialsAsync(dto.Items.Select(item => (item.MaterialId, item.Quantity)), cancellationToken);
        string requestNumber = $"PR-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        var request = new PurchaseRequest
        {
            ProjectId = project.Id,
            RequestNumber = requestNumber,
            RequestedByUserId = user.Id,
            RequestDate = DateTime.UtcNow,
            RequiredDate = dto.RequiredDate,
            Status = PurchaseRequestStatus.Taslak,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim()
        };
        await _unitOfWork.Repository<PurchaseRequest>().AddAsync(request, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var requestItems = dto.Items.Select(input => new PurchaseRequestItem
        {
            PurchaseRequestId = request.Id,
            MaterialId = input.MaterialId,
            RequestedQuantity = input.Quantity,
            Unit = materials[input.MaterialId].Unit.ToString(),
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim()
        }).ToList();
        await _unitOfWork.Repository<PurchaseRequestItem>().AddRangeAsync(requestItems, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await GetRequestsAsync(project.Id, cancellationToken)).First(requestDto => requestDto.Id == request.Id);
    }

    public async Task<PurchaseRequestDto> ChangeRequestStatusAsync(
        int id,
        PurchaseRequestStatus status,
        CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<PurchaseRequest>();
        var request = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Satın alma talebi bulunamadı.", "PURCHASE_REQUEST_NOT_FOUND");

        bool canManage = _sessionContext.CurrentRole is { } role && _authorizationService.CanManageInventory(role);
        bool canApprove = _sessionContext.CurrentRole is { } approvalRole && _authorizationService.CanApprovePurchaseRequests(approvalRole);
        bool validTransition = request.Status switch
        {
            PurchaseRequestStatus.Taslak => status == PurchaseRequestStatus.Beklemede && canManage,
            PurchaseRequestStatus.Beklemede => (status is PurchaseRequestStatus.Onaylandi or PurchaseRequestStatus.Reddedildi) && canApprove,
            _ => false
        };
        if (!validTransition)
        {
            throw new BusinessException("Satın alma talebi için geçersiz durum geçişi veya yetersiz yetki.", "PURCHASE_REQUEST_TRANSITION_INVALID");
        }

        request.Status = status;
        repository.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await GetRequestsAsync(request.ProjectId, cancellationToken)).First(requestDto => requestDto.Id == request.Id);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Satın alma talebi oluşturma yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }

    internal async Task<Dictionary<int, Material>> GetAndValidateMaterialsAsync(
        IEnumerable<(int MaterialId, decimal Quantity)> requestedItems,
        CancellationToken cancellationToken)
    {
        var items = requestedItems.ToList();
        if (items.Any(item => item.Quantity <= 0))
        {
            throw new BusinessException("Talep edilen malzeme miktarı sıfırdan büyük olmalıdır.", "PURCHASE_QUANTITY_INVALID");
        }
        int[] materialIds = items.Select(item => item.MaterialId).Distinct().ToArray();
        var materials = await _unitOfWork.Repository<Material>().GetAsync(
            material => materialIds.Contains(material.Id),
            null,
            cancellationToken);
        if (materials.Count != materialIds.Length)
        {
            throw new BusinessException("Talepte bulunmayan veya pasif malzeme seçimi var.", "MATERIAL_NOT_FOUND");
        }
        return materials.ToDictionary(material => material.Id);
    }
}

/// <summary>
/// Satın alma sipariş durumlarını, teslimat miktarlarını ve otomatik stok girişlerini yönetir.
/// </summary>
public sealed class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionContext _sessionContext;
    private readonly IAuthorizationService _authorizationService;

    public PurchaseOrderService(IUnitOfWork unitOfWork, ISessionContext sessionContext, IAuthorizationService authorizationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _sessionContext = sessionContext ?? throw new ArgumentNullException(nameof(sessionContext));
        _authorizationService = authorizationService ?? throw new ArgumentNullException(nameof(authorizationService));
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetOrdersAsync(
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var requests = await _unitOfWork.Repository<PurchaseRequest>().GetAsync(
            projectId.HasValue ? request => request.ProjectId == projectId.Value : null,
            null,
            cancellationToken,
            request => request.Project);
        if (requests.Count == 0)
        {
            return Array.Empty<PurchaseOrderDto>();
        }
        int[] requestIds = requests.Select(request => request.Id).ToArray();
        var orders = await _unitOfWork.Repository<PurchaseOrder>().GetAsync(
            order => order.PurchaseRequestId.HasValue && requestIds.Contains(order.PurchaseRequestId.Value),
            query => query.OrderByDescending(order => order.OrderDate),
            cancellationToken,
            order => order.Supplier);
        if (orders.Count == 0)
        {
            return Array.Empty<PurchaseOrderDto>();
        }

        int[] orderIds = orders.Select(order => order.Id).ToArray();
        var items = await _unitOfWork.Repository<PurchaseOrderItem>().GetAsync(
            item => orderIds.Contains(item.PurchaseOrderId),
            null,
            cancellationToken,
            item => item.Material);
        var requestById = requests.ToDictionary(request => request.Id);
        var itemsByOrder = items.GroupBy(item => item.PurchaseOrderId).ToDictionary(group => group.Key, group => group.ToList());

        return orders.Select(order =>
        {
            var request = requestById[order.PurchaseRequestId!.Value];
            return new PurchaseOrderDto(
                order.Id,
                order.OrderNumber,
                request.Id,
                request.RequestNumber,
                request.ProjectId,
                request.Project.Name,
                order.SupplierId,
                order.Supplier.CompanyName,
                order.OrderDate,
                order.ExpectedDeliveryDate,
                order.TotalAmount,
                order.Status,
                order.DeliveryAddress,
                itemsByOrder.TryGetValue(order.Id, out var orderItems)
                    ? orderItems.Select(item => new PurchaseOrderItemDto(
                        item.Id,
                        item.MaterialId,
                        item.Material.Code,
                        item.Material.Name,
                        item.Quantity,
                        item.UnitPrice,
                        item.TotalPrice,
                        item.DeliveredQuantity,
                        item.Quantity - item.DeliveredQuantity)).ToList()
                    : Array.Empty<PurchaseOrderItemDto>());
        }).ToList();
    }

    public async Task<PurchaseOrderDto> CreateOrderFromRequestAsync(
        CreatePurchaseOrderDto dto,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var request = await _unitOfWork.Repository<PurchaseRequest>().GetByIdAsync(dto.PurchaseRequestId, cancellationToken)
            ?? throw new BusinessException("Siparişe dönüştürülecek talep bulunamadı.", "PURCHASE_REQUEST_NOT_FOUND");
        if (request.Status != PurchaseRequestStatus.Onaylandi)
        {
            throw new BusinessException("Yalnızca onaylanmış satın alma talebi siparişe dönüştürülebilir.", "PURCHASE_REQUEST_NOT_APPROVED");
        }
        bool alreadyOrdered = await _unitOfWork.Repository<PurchaseOrder>().AnyAsync(
            order => order.PurchaseRequestId == request.Id,
            cancellationToken);
        if (alreadyOrdered)
        {
            throw new BusinessException("Bu talep için daha önce sipariş oluşturulmuş.", "PURCHASE_ORDER_DUPLICATE");
        }
        var supplier = await _unitOfWork.Repository<Supplier>().GetByIdAsync(dto.SupplierId, cancellationToken)
            ?? throw new BusinessException("Seçilen tedarikçi bulunamadı.", "SUPPLIER_NOT_FOUND");
        var requestItems = await _unitOfWork.Repository<PurchaseRequestItem>().GetAsync(
            item => item.PurchaseRequestId == request.Id,
            null,
            cancellationToken,
            item => item.Material);
        if (requestItems.Count == 0)
        {
            throw new BusinessException("Sipariş oluşturmak için talepte malzeme kalemi bulunmalıdır.", "PURCHASE_REQUEST_EMPTY");
        }

        var order = new PurchaseOrder
        {
            OrderNumber = $"PO-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            PurchaseRequestId = request.Id,
            SupplierId = supplier.Id,
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = dto.ExpectedDeliveryDate,
            TotalAmount = requestItems.Sum(item => item.RequestedQuantity * item.Material.UnitPrice),
            Status = PurchaseOrderStatus.TedarikciyeGonderildi,
            DeliveryAddress = string.IsNullOrWhiteSpace(dto.DeliveryAddress) ? null : dto.DeliveryAddress.Trim()
        };
        order.Items = requestItems.Select(item => new PurchaseOrderItem
        {
            PurchaseOrder = order,
            MaterialId = item.MaterialId,
            Quantity = item.RequestedQuantity,
            UnitPrice = item.Material.UnitPrice,
            TotalPrice = item.RequestedQuantity * item.Material.UnitPrice,
            DeliveredQuantity = 0
        }).ToList();
        request.Status = PurchaseRequestStatus.SipariseDonustu;
        await _unitOfWork.Repository<PurchaseOrder>().AddAsync(order, cancellationToken);
        _unitOfWork.Repository<PurchaseRequest>().Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await GetOrdersAsync(request.ProjectId, cancellationToken)).First(orderDto => orderDto.Id == order.Id);
    }

    public async Task<PurchaseOrderDto> ChangeOrderStatusAsync(
        int id,
        PurchaseOrderStatus status,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        var repository = _unitOfWork.Repository<PurchaseOrder>();
        var order = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new BusinessException("Satın alma siparişi bulunamadı.", "PURCHASE_ORDER_NOT_FOUND");
        bool canCancel = status == PurchaseOrderStatus.Iptal &&
                         (order.Status is PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim);
        if (!canCancel)
        {
            throw new BusinessException("Satın alma siparişi için geçersiz durum geçişi.", "PURCHASE_ORDER_TRANSITION_INVALID");
        }
        order.Status = status;
        repository.Update(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await GetOrdersAsync(order.PurchaseRequestId.HasValue ? (await _unitOfWork.Repository<PurchaseRequest>().GetByIdAsync(order.PurchaseRequestId.Value, cancellationToken))?.ProjectId : null, cancellationToken))
            .First(orderDto => orderDto.Id == order.Id);
    }

    public async Task<PurchaseOrderDto> ReceiveDeliveryAsync(
        ReceivePurchaseDeliveryDto dto,
        CancellationToken cancellationToken = default)
    {
        EnsureManagePermission();
        if (dto.Items == null || dto.Items.Count == 0 || dto.Items.Any(item => item.Quantity <= 0) ||
            dto.Items.Select(item => item.PurchaseOrderItemId).Distinct().Count() != dto.Items.Count)
        {
            throw new BusinessException("Teslim alımında farklı sipariş kalemleri için pozitif miktar giriniz.", "PURCHASE_DELIVERY_INVALID");
        }

        var order = await _unitOfWork.Repository<PurchaseOrder>().GetByIdAsync(dto.PurchaseOrderId, cancellationToken)
            ?? throw new BusinessException("Teslim alınacak sipariş bulunamadı.", "PURCHASE_ORDER_NOT_FOUND");
        if (order.Status is not (PurchaseOrderStatus.TedarikciyeGonderildi or PurchaseOrderStatus.KismiTeslim))
        {
            throw new BusinessException("Yalnızca açık veya kısmen teslim edilmiş siparişe teslimat alınabilir.", "PURCHASE_DELIVERY_STATUS_INVALID");
        }
        if (order.PurchaseRequestId is not int requestId)
        {
            throw new BusinessException("Siparişin şantiye bağlantısı bulunamadı.", "PURCHASE_ORDER_PROJECT_REQUIRED");
        }
        var request = await _unitOfWork.Repository<PurchaseRequest>().GetByIdAsync(requestId, cancellationToken)
            ?? throw new BusinessException("Siparişin satın alma talebi bulunamadı.", "PURCHASE_REQUEST_NOT_FOUND");
        var warehouse = await _unitOfWork.Repository<Warehouse>().GetByIdAsync(dto.WarehouseId, cancellationToken)
            ?? throw new BusinessException("Teslimat için depo bulunamadı.", "WAREHOUSE_NOT_FOUND");
        if (warehouse.ProjectId.HasValue && warehouse.ProjectId.Value != request.ProjectId)
        {
            throw new BusinessException("Teslimat deposu farklı bir şantiyeye bağlıdır.", "WAREHOUSE_PROJECT_MISMATCH");
        }

        var orderItems = await _unitOfWork.Repository<PurchaseOrderItem>().GetAsync(
            item => item.PurchaseOrderId == order.Id,
            null,
            cancellationToken,
            item => item.Material);
        var orderItemById = orderItems.ToDictionary(item => item.Id);
        var receivedMovements = new List<StockMovement>();
        foreach (var deliveryItem in dto.Items)
        {
            if (!orderItemById.TryGetValue(deliveryItem.PurchaseOrderItemId, out var orderItem))
            {
                throw new BusinessException("Teslimat kalemi seçilen siparişe ait değil.", "PURCHASE_DELIVERY_ITEM_INVALID");
            }
            decimal remainingQuantity = orderItem.Quantity - orderItem.DeliveredQuantity;
            if (deliveryItem.Quantity > remainingQuantity)
            {
                throw new BusinessException(
                    $"'{orderItem.Material.Name}' için sipariş miktarı aşılamaz. Kalan: {remainingQuantity} {orderItem.Material.Unit}.",
                    "PURCHASE_DELIVERY_EXCEEDS_ORDER");
            }

            orderItem.DeliveredQuantity += deliveryItem.Quantity;
            receivedMovements.Add(new StockMovement
            {
                MovementType = StockMovementType.Giris,
                ProjectId = request.ProjectId,
                WarehouseId = warehouse.Id,
                MaterialId = orderItem.MaterialId,
                Quantity = deliveryItem.Quantity,
                UnitPrice = orderItem.UnitPrice,
                TotalAmount = deliveryItem.Quantity * orderItem.UnitPrice,
                MovementDate = DateTime.UtcNow,
                DocumentNumber = string.IsNullOrWhiteSpace(dto.DocumentNumber) ? null : dto.DocumentNumber.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? $"{order.OrderNumber} sipariş teslimatı" : dto.Description.Trim()
            });
        }

        await _unitOfWork.Repository<StockMovement>().AddRangeAsync(receivedMovements, cancellationToken);
        bool fullyDelivered = orderItems.All(item => item.DeliveredQuantity >= item.Quantity);
        order.Status = fullyDelivered ? PurchaseOrderStatus.Tamamlandi : PurchaseOrderStatus.KismiTeslim;
        _unitOfWork.Repository<PurchaseOrder>().Update(order);
        foreach (var orderItem in orderItems)
        {
            _unitOfWork.Repository<PurchaseOrderItem>().Update(orderItem);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await GetOrdersAsync(request.ProjectId, cancellationToken)).First(orderDto => orderDto.Id == order.Id);
    }

    private void EnsureManagePermission()
    {
        if (_sessionContext.CurrentRole is not { } role || !_authorizationService.CanManageInventory(role))
        {
            throw new BusinessException("Satın alma siparişi yönetimi için yetkiniz bulunmamaktadır.", "AUTH_FORBIDDEN");
        }
    }
}
