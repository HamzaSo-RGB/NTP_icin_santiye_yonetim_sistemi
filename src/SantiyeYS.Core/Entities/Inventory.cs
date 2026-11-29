using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Malzeme tedarikçisi / satıcı firma.
/// </summary>
public class Supplier : BaseEntity
{
    /// <summary>
    /// Tedarikçi ticari unvanı.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// İrtibat kişisi adı.
    /// </summary>
    public string ContactPerson { get; set; } = string.Empty;

    /// <summary>
    /// Telefon numarası.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// E-posta adresi.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Vergi dairesi ve numarası.
    /// </summary>
    public string? TaxNumber { get; set; }
    public string? TaxOffice { get; set; }

    /// <summary>
    /// Firma adresi.
    /// </summary>
    public string? Address { get; set; }

    // İlişkiler
    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
}

/// <summary>
/// Şantiye inşaat malzemesi kartı.
/// </summary>
public class Material : BaseEntity
{
    /// <summary>
    /// Malzeme kodu (örn: MLZ-BTM-01).
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Malzeme adı (örn: C30 Hazır Beton, Q14 Nervürlü Demir vb.).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Malzeme kategorisi.
    /// </summary>
    public MaterialCategory Category { get; set; }

    /// <summary>
    /// Ölçü birimi.
    /// </summary>
    public MaterialUnit Unit { get; set; }

    /// <summary>
    /// Minimum kritik stok seviyesi.
    /// </summary>
    public decimal MinimumStockLevel { get; set; }

    /// <summary>
    /// Tahmini birim fiyat (TL).
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Malzeme açıklaması ve teknik özellikleri.
    /// </summary>
    public string? Description { get; set; }

    // İlişkiler
    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public virtual ICollection<PurchaseRequestItem> PurchaseRequestItems { get; set; } = new List<PurchaseRequestItem>();
    public virtual ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();
}

/// <summary>
/// Şantiye malzeme deposu.
/// </summary>
public class Warehouse : BaseEntity
{
    /// <summary>
    /// Depo kodu (örn: DP-IST-01).
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Depo adı (örn: Ana Şantiye Deposu, Demir Sahası Deposu).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Bağlı olduğu proje/şantiye ID (Opsiyonel - merkez depo olabilir).
    /// </summary>
    public int? ProjectId { get; set; }
    public virtual Project? Project { get; set; }

    /// <summary>
    /// Depo konumu / adresi.
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// Depo sorumlusu personel ID (Opsiyonel).
    /// </summary>
    public int? ManagerEmployeeId { get; set; }
    public virtual Employee? ManagerEmployee { get; set; }

    // İlişkiler
    public virtual ICollection<StockMovement> SourceStockMovements { get; set; } = new List<StockMovement>();
    public virtual ICollection<StockMovement> DestinationStockMovements { get; set; } = new List<StockMovement>();
}

/// <summary>
/// Malzeme stok giriş, çıkış veya depolar arası transfer hareketi.
/// </summary>
public class StockMovement : BaseEntity
{
    /// <summary>
    /// Hareket tipi (Giriş, Çıkış, Transfer, İade).
    /// </summary>
    public StockMovementType MovementType { get; set; }

    /// <summary>
    /// İlgili proje/şantiye ID (Opsiyonel).
    /// </summary>
    public int? ProjectId { get; set; }
    public virtual Project? Project { get; set; }

    /// <summary>
    /// Çıkış yapılan veya giriş yapılan depo ID.
    /// </summary>
    public int WarehouseId { get; set; }
    public virtual Warehouse Warehouse { get; set; } = null!;

    /// <summary>
    /// Transfer durumunda hedef depo ID (Opsiyonel).
    /// </summary>
    public int? DestinationWarehouseId { get; set; }
    public virtual Warehouse? DestinationWarehouse { get; set; }

    /// <summary>
    /// Hareket gören malzeme ID.
    /// </summary>
    public int MaterialId { get; set; }
    public virtual Material Material { get; set; } = null!;

    /// <summary>
    /// Hareket miktarı.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Hareket anındaki birim fiyat (TL).
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Toplam hareket tutarı (Quantity * UnitPrice) (TL).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Hareket tarihi.
    /// </summary>
    public DateTime MovementDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// İrsaliye, fiş veya belge numarası.
    /// </summary>
    public string? DocumentNumber { get; set; }

    /// <summary>
    /// Açıklama ve notlar.
    /// </summary>
    public string? Description { get; set; }
}
