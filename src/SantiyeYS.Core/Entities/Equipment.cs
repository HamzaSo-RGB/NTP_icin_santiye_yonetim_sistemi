using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye iş makinesi veya ekipmanı (Vinç, Ekskavatör, Kamyon, Jeneratör vb.).
/// </summary>
public class Equipment : BaseEntity
{
    /// <summary>
    /// Ekipman / Makine adı.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Plaka veya Seri Numarası.
    /// </summary>
    public string SerialOrPlateNumber { get; set; } = string.Empty;

    /// <summary>
    /// Marka (örn: CAT, Komatsu, Volvo).
    /// </summary>
    public string Make { get; set; } = string.Empty;

    /// <summary>
    /// Model (örn: 320D, PC200).
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// Üretim yılı.
    /// </summary>
    public int? Year { get; set; }

    /// <summary>
    /// Ekipman kategorisi / tipi (Ağır İş Makinesi, Taşıt, El Aleti, Elektrik Grubu vb.).
    /// </summary>
    public string EquipmentType { get; set; } = string.Empty;

    /// <summary>
    /// Ekipman çalışma ve kullanılabilirlik durumu.
    /// </summary>
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Musait;

    /// <summary>
    /// Saatlik / Günlük kira veya amortisman maliyeti (TL).
    /// </summary>
    public decimal HourlyRate { get; set; } = 0;

    // İlişkiler
    public virtual ICollection<EquipmentAssignment> Assignments { get; set; } = new List<EquipmentAssignment>();
    public virtual ICollection<EquipmentMaintenance> Maintenances { get; set; } = new List<EquipmentMaintenance>();
}

/// <summary>
/// Ekipmanın bir şantiyeye ve operatöre tahsisi / ataması.
/// </summary>
public class EquipmentAssignment : BaseEntity
{
    /// <summary>
    /// İlgili ekipman ID.
    /// </summary>
    public int EquipmentId { get; set; }
    public virtual Equipment Equipment { get; set; } = null!;

    /// <summary>
    /// Tahsis edilen proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Sorumlu operatör / şoför personel ID (Opsiyonel).
    /// </summary>
    public int? OperatorEmployeeId { get; set; }
    public virtual Employee? OperatorEmployee { get; set; }

    /// <summary>
    /// Tahsis başlangıç tarihi.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Tahsis bitiş tarihi (Opsiyonel).
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Tahsis notu ve görev amacı.
    /// </summary>
    public string? AssignmentPurpose { get; set; }
}

/// <summary>
/// Ekipman periyodik bakım veya arıza onarım kaydı.
/// </summary>
public class EquipmentMaintenance : BaseEntity
{
    /// <summary>
    /// İlgili ekipman ID.
    /// </summary>
    public int EquipmentId { get; set; }
    public virtual Equipment Equipment { get; set; } = null!;

    /// <summary>
    /// Bakım veya onarım tarihi.
    /// </summary>
    public DateTime MaintenanceDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Bakım tipi (Periyodik Bakım, Arıza Onarım, Parça Değişimi vb.).
    /// </summary>
    public string MaintenanceType { get; set; } = string.Empty;

    /// <summary>
    /// Yapılan işlemlerin detaylı açıklaması.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Bakım / onarım toplam maliyeti (TL).
    /// </summary>
    public decimal Cost { get; set; }

    /// <summary>
    /// Bakımı yapan servis veya firma adı.
    /// </summary>
    public string? ServiceProvider { get; set; }

    /// <summary>
    /// Bir sonraki planlanan bakım tarihi (Opsiyonel).
    /// </summary>
    public DateTime? NextMaintenanceDate { get; set; }
}
