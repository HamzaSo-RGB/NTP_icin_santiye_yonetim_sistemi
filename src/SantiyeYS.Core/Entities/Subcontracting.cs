using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiyede iş yapan alt yüklenici / taşeron firma.
/// </summary>
public class Subcontractor : BaseEntity
{
    /// <summary>
    /// Taşeron firma ticari unvanı.
    /// </summary>
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// Yetkili kişi adı soyadı.
    /// </summary>
    public string ContactPerson { get; set; } = string.Empty;

    /// <summary>
    /// İletişim telefonu.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// E-posta adresi.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Vergi dairesi.
    /// </summary>
    public string? TaxOffice { get; set; }

    /// <summary>
    /// Vergi kimlik numarası.
    /// </summary>
    public string? TaxNumber { get; set; }

    /// <summary>
    /// Uzmanlık ve faaliyet alanı (Kalıp, Demir, Boya, Sıva, Mekanik vb.).
    /// </summary>
    public string TradeCategory { get; set; } = string.Empty;

    /// <summary>
    /// Şirket adresi.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Taşeronun aktiflik durumu.
    /// </summary>
    public bool IsActive { get; set; } = true;

    // İlişkiler
    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    public virtual ICollection<ProgressPayment> ProgressPayments { get; set; } = new List<ProgressPayment>();
}

/// <summary>
/// Taşeron ile imzalanan sözleşme.
/// </summary>
public class Contract : BaseEntity
{
    /// <summary>
    /// Sözleşmenin ait olduğu proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Taşeron ID.
    /// </summary>
    public int SubcontractorId { get; set; }
    public virtual Subcontractor Subcontractor { get; set; } = null!;

    /// <summary>
    /// Sözleşme numarası / Kodu.
    /// </summary>
    public string ContractNumber { get; set; } = string.Empty;

    /// <summary>
    /// Sözleşme başlığı veya işin tanımı.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Toplam sözleşme bedeli (TL).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Sözleşme başlangıç tarihi.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Sözleşme bitiş tarihi.
    /// </summary>
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Sözleşme durumu.
    /// </summary>
    public ContractStatus Status { get; set; } = ContractStatus.Yururlukte;

    /// <summary>
    /// Teminat tutarı / Kesinti oranı (%).
    /// </summary>
    public decimal RetentionRate { get; set; } = 5;

    public virtual ICollection<ContractItem> Items { get; set; } = new List<ContractItem>();
    public virtual ICollection<ProgressPayment> ProgressPayments { get; set; } = new List<ProgressPayment>();
}

/// <summary>
/// Taşeron sözleşmesi iş kalemi (Poz).
/// </summary>
public class ContractItem : BaseEntity
{
    public int ContractId { get; set; }
    public virtual Contract Contract { get; set; } = null!;

    public string PozNo { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

/// <summary>
/// Taşeron hakediş belgesi.
/// </summary>
public class ProgressPayment : BaseEntity
{
    /// <summary>
    /// İlgili proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// İlgili taşeron ID.
    /// </summary>
    public int SubcontractorId { get; set; }
    public virtual Subcontractor Subcontractor { get; set; } = null!;

    /// <summary>
    /// İlgili sözleşme ID.
    /// </summary>
    public int ContractId { get; set; }
    public virtual Contract Contract { get; set; } = null!;

    /// <summary>
    /// Hakediş no (örn: 1, 2, 3...).
    /// </summary>
    public int PaymentNumber { get; set; }

    /// <summary>
    /// Hakediş dönemi (örn: "Kasım 2026").
    /// </summary>
    public string Period { get; set; } = string.Empty;

    /// <summary>
    /// Brüt hakediş tutarı (TL).
    /// </summary>
    public decimal GrossAmount { get; set; }

    /// <summary>
    /// Kesintiler toplamı (Stopaj, ceza, teminat, malzeme kesintisi vb.) (TL).
    /// </summary>
    public decimal TotalDeductions { get; set; }

    /// <summary>
    /// Net ödenecek hakediş tutarı (TL).
    /// </summary>
    public decimal NetAmount { get; set; }

    /// <summary>
    /// Avans mahsup tutarı (TL).
    /// </summary>
    public decimal AdvanceDeduction { get; set; }

    /// <summary>
    /// Opsiyonel stopaj oranı (%).
    /// </summary>
    public decimal WithholdingRate { get; set; }

    /// <summary>
    /// KDV oranı (%).
    /// </summary>
    public decimal VatRate { get; set; } = 20m;

    /// <summary>
    /// Hesaplanan KDV tutarı (TL).
    /// </summary>
    public decimal VatAmount { get; set; }

    /// <summary>
    /// Hakediş durumu.
    /// </summary>
    public ProgressPaymentStatus Status { get; set; } = ProgressPaymentStatus.Taslak;

    /// <summary>
    /// Hakediş kalemleri.
    /// </summary>
    public virtual ICollection<ProgressPaymentItem> Items { get; set; } = new List<ProgressPaymentItem>();
}

/// <summary>
/// Hakediş metraj ve imalat kalemi.
/// </summary>
public class ProgressPaymentItem : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu hakediş ID.
    /// </summary>
    public int ProgressPaymentId { get; set; }
    public virtual ProgressPayment ProgressPayment { get; set; } = null!;

    /// <summary>
    /// İlgili sözleşme iş kalemi ID.
    /// </summary>
    public int? ContractItemId { get; set; }
    public virtual ContractItem? ContractItem { get; set; }

    /// <summary>
    /// Poz numarası.
    /// </summary>
    public string? PozNo { get; set; }

    /// <summary>
    /// İmalat / İş kalemi tanımı.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Önceki onaylı kümülatif metraj.
    /// </summary>
    public decimal PreviousCumulativeQuantity { get; set; }

    /// <summary>
    /// Bu hakedişteki toplam kümülatif metraj.
    /// </summary>
    public decimal CumulativeQuantity { get; set; }

    /// <summary>
    /// Gerçekleştirilen metraj / miktar (Bu dönem).
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Ölçü birimi (m2, m3, ton vb.).
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Sözleşme birim fiyatı (TL).
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Toplam satır tutarı (Quantity * UnitPrice) (TL).
    /// </summary>
    public decimal TotalPrice { get; set; }
}
