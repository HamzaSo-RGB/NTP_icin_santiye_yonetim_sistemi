using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye malzeme satın alma talebi.
/// </summary>
public class PurchaseRequest : BaseEntity
{
    /// <summary>
    /// Talebin ait olduğu proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Talep numarası (örn: PR-2026-001).
    /// </summary>
    public string RequestNumber { get; set; } = string.Empty;

    /// <summary>
    /// Talebi oluşturan kullanıcı ID.
    /// </summary>
    public int RequestedByUserId { get; set; }
    public virtual User RequestedByUser { get; set; } = null!;

    /// <summary>
    /// Talep tarihi.
    /// </summary>
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// İhtiyaç duyulan hedef teslim tarihi.
    /// </summary>
    public DateTime? RequiredDate { get; set; }

    /// <summary>
    /// Talep onay durumu.
    /// </summary>
    public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Beklemede;

    /// <summary>
    /// Talep açıklaması ve gerekçesi.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Talep kalemleri.
    /// </summary>
    public virtual ICollection<PurchaseRequestItem> Items { get; set; } = new List<PurchaseRequestItem>();
}

/// <summary>
/// Satın alma talebi malzeme kalemi.
/// </summary>
public class PurchaseRequestItem : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu talep ID.
    /// </summary>
    public int PurchaseRequestId { get; set; }
    public virtual PurchaseRequest PurchaseRequest { get; set; } = null!;

    /// <summary>
    /// Talep edilen malzeme ID.
    /// </summary>
    public int MaterialId { get; set; }
    public virtual Material Material { get; set; } = null!;

    /// <summary>
    /// Talep edilen miktar.
    /// </summary>
    public decimal RequestedQuantity { get; set; }

    /// <summary>
    /// Malzeme ölçü birimi (bilgi amaçlı).
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Satır açıklaması.
    /// </summary>
    public string? Description { get; set; }
}

/// <summary>
/// Tedarikçiye verilen resmi satın alma siparişi.
/// </summary>
public class PurchaseOrder : BaseEntity
{
    /// <summary>
    /// Sipariş numarası (örn: PO-2026-001).
    /// </summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Varsa ilgili satın alma talebi ID (Opsiyonel).
    /// </summary>
    public int? PurchaseRequestId { get; set; }
    public virtual PurchaseRequest? PurchaseRequest { get; set; }

    /// <summary>
    /// Sipariş verilen tedarikçi ID.
    /// </summary>
    public int SupplierId { get; set; }
    public virtual Supplier Supplier { get; set; } = null!;

    /// <summary>
    /// Sipariş tarihi.
    /// </summary>
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Beklenen teslim tarihi.
    /// </summary>
    public DateTime? ExpectedDeliveryDate { get; set; }

    /// <summary>
    /// Toplam sipariş tutarı (TL).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Sipariş durumu.
    /// </summary>
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Taslak;

    /// <summary>
    /// Teslimat adresi ve notlar.
    /// </summary>
    public string? DeliveryAddress { get; set; }

    /// <summary>
    /// Sipariş kalemleri.
    /// </summary>
    public virtual ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
}

/// <summary>
/// Satın alma sipariş malzeme kalemi.
/// </summary>
public class PurchaseOrderItem : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu sipariş ID.
    /// </summary>
    public int PurchaseOrderId { get; set; }
    public virtual PurchaseOrder PurchaseOrder { get; set; } = null!;

    /// <summary>
    /// Sipariş edilen malzeme ID.
    /// </summary>
    public int MaterialId { get; set; }
    public virtual Material Material { get; set; } = null!;

    /// <summary>
    /// Sipariş miktarı.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Anlaşılan birim fiyat (TL).
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Toplam tutar (Quantity * UnitPrice) (TL).
    /// </summary>
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// Teslim alınan miktar (Kısmi teslimat takibi için).
    /// </summary>
    public decimal DeliveredQuantity { get; set; } = 0;
}
