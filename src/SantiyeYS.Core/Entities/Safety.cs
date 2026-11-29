using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye İSG iş kazası veya ramak kala olayı.
/// </summary>
public class SafetyIncident : BaseEntity
{
    /// <summary>
    /// Olayın meydana geldiği proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Olayın meydana geldiği tarih ve saat.
    /// </summary>
    public DateTime IncidentDate { get; set; }

    /// <summary>
    /// Olay yeri / şantiye mahali.
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// Olay ağırlık derecesi.
    /// </summary>
    public IncidentSeverity Severity { get; set; }

    /// <summary>
    /// Olayın detaylı açıklaması.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Varsa yaralanan/etkilenen personel ID (Opsiyonel).
    /// </summary>
    public int? InjuredEmployeeId { get; set; }
    public virtual Employee? InjuredEmployee { get; set; }

    /// <summary>
    /// Alınan acil önlemler ve düzeltici faaliyetler.
    /// </summary>
    public string? PreventiveActions { get; set; }

    /// <summary>
    /// Raporu hazırlayan İSG uzmanı / kişi adı.
    /// </summary>
    public string ReportedBy { get; set; } = string.Empty;
}

/// <summary>
/// Şantiye İSG eğitimi oturumu.
/// </summary>
public class SafetyTraining : BaseEntity
{
    /// <summary>
    /// Eğitim konusu / başlığı (Yüksekte Çalışma, Yangın Güvenliği, Temel İSG vb.).
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Eğitimin yapıldığı tarih.
    /// </summary>
    public DateTime TrainingDate { get; set; }

    /// <summary>
    /// Eğitimi veren uzman / eğitmen.
    /// </summary>
    public string TrainerName { get; set; } = string.Empty;

    /// <summary>
    /// Eğitim süresi (saat).
    /// </summary>
    public decimal DurationHours { get; set; }

    /// <summary>
    /// Eğitim açıklaması ve içerik özeti.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Eğitime katılan personeller.
    /// </summary>
    public virtual ICollection<SafetyTrainingAttendee> Attendees { get; set; } = new List<SafetyTrainingAttendee>();
}

/// <summary>
/// İSG eğitimine katılan personel ve başarı durumu.
/// </summary>
public class SafetyTrainingAttendee : BaseEntity
{
    /// <summary>
    /// İlgili eğitim ID.
    /// </summary>
    public int SafetyTrainingId { get; set; }
    public virtual SafetyTraining SafetyTraining { get; set; } = null!;

    /// <summary>
    /// Katılan personel ID.
    /// </summary>
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;

    /// <summary>
    /// Sınavı/Eğitimi başarıyla tamamladı mı?
    /// </summary>
    public bool HasPassed { get; set; } = true;

    /// <summary>
    /// Varsa sertifika veya katılım belge numarası.
    /// </summary>
    public string? CertificateNumber { get; set; }
}

/// <summary>
/// Kişisel Koruyucu Donanım (KKD) zimmet kaydı (Baret, Yelek, Emniyet Kemeri vb.).
/// </summary>
public class PpeIssue : BaseEntity
{
    /// <summary>
    /// KKD teslim edilen personel ID.
    /// </summary>
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;

    /// <summary>
    /// KKD tipi (Baret, Çelik Burunlu Ayakkabı, Emniyet Kemeri, Reflektörlü Yelek vb.).
    /// </summary>
    public string PpeType { get; set; } = string.Empty;

    /// <summary>
    /// Zimmet teslim tarihi.
    /// </summary>
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Teslim edilen adet/miktar.
    /// </summary>
    public int Quantity { get; set; } = 1;

    /// <summary>
    /// Varsa iade tarihi.
    /// </summary>
    public DateTime? ReturnDate { get; set; }

    /// <summary>
    /// Zimmet durumu veya notlar (Kullanımda, İade Edildi, Kayıp/Hasarlı).
    /// </summary>
    public string Status { get; set; } = "Kullanımda";
}
