using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye kalite kontrol denetim tutanağı.
/// </summary>
public class QualityInspection : BaseEntity
{
    /// <summary>
    /// Denetimin yapıldığı proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Denetim tarihi.
    /// </summary>
    public DateTime InspectionDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Denetimi gerçekleştiren mühendis/mimar.
    /// </summary>
    public string InspectorName { get; set; } = string.Empty;

    /// <summary>
    /// Denetim yapılan mahal/blok/kat (örn: A Blok 3. Kat Beton Dökümü Öncesi).
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// Denetlenen imalat konusu.
    /// </summary>
    public string Subject { get; set; } = string.Empty;

    /// <summary>
    /// Denetim sonuç durumu.
    /// </summary>
    public InspectionStatus Status { get; set; } = InspectionStatus.Uygun;

    /// <summary>
    /// Denetim notları ve bulguları.
    /// </summary>
    public string? Remarks { get; set; }

    /// <summary>
    /// Tespit edilen eksik ve kusur kalemleri (Punch list).
    /// </summary>
    public virtual ICollection<PunchItem> PunchItems { get; set; } = new List<PunchItem>();
}

/// <summary>
/// Kalite denetiminde tespit edilen eksiklik veya düzeltme kalemi (Punch Item).
/// </summary>
public class PunchItem : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu denetim ID.
    /// </summary>
    public int QualityInspectionId { get; set; }
    public virtual QualityInspection QualityInspection { get; set; } = null!;

    /// <summary>
    /// Eksik veya kusurun tanımı.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Kusur önem derecesi.
    /// </summary>
    public PunchItemSeverity Severity { get; set; } = PunchItemSeverity.Orta;

    /// <summary>
    /// Düzeltmeden sorumlu kişi veya taşeron adı.
    /// </summary>
    public string? ResponsibleParty { get; set; }

    /// <summary>
    /// Kusurun giderilmesi için verilen hedef tarih.
    /// </summary>
    public DateTime? TargetDate { get; set; }

    /// <summary>
    /// Kusur giderildi mi?
    /// </summary>
    public bool IsResolved { get; set; } = false;

    /// <summary>
    /// Giderilme tarihi.
    /// </summary>
    public DateTime? ResolvedDate { get; set; }
}
