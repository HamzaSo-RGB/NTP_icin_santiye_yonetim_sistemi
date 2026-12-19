using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye çalışanı / personel varlığı. Person soyut sınıfından türer.
/// </summary>
public class Employee : Person
{
    /// <summary>
    /// Personel unvanı (Formen, Kalıpçı, Demirci, Şantiye Şefi, Harita Mühendisi vb.).
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Günlük yevmiye / taban ücret (TL).
    /// </summary>
    public decimal DailyWage { get; set; }

    /// <summary>
    /// Bağlı olduğu ekip / posta (Kalıp Ekibi, Demir Ekibi, İnce İşler vb.).
    /// </summary>
    public string? Team { get; set; }

    /// <summary>
    /// Taşeron personeli ise ilgili taşeron ID (Opsiyonel).
    /// </summary>
    public int? SubcontractorId { get; set; }
    public virtual Subcontractor? Subcontractor { get; set; }

    /// <summary>
    /// Personelin bağlı olduğu şantiye ID (Opsiyonel).
    /// </summary>
    public int? ProjectId { get; set; }
    public virtual Project? Project { get; set; }

    /// <summary>
    /// İşe başlama tarihi.
    /// </summary>
    public DateTime HireDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// İşten çıkış tarihi (Dolu ise personel pasif sayılır).
    /// </summary>
    public DateTime? TerminationDate { get; set; }

    /// <summary>
    /// Aktif çalışma durumu.
    /// </summary>
    public bool IsActive { get; set; } = true;

    // İlişkiler
    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public virtual ICollection<Advance> Advances { get; set; } = new List<Advance>();
    public virtual ICollection<EquipmentAssignment> EquipmentAssignments { get; set; } = new List<EquipmentAssignment>();
    public virtual ICollection<PpeIssue> PpeIssues { get; set; } = new List<PpeIssue>();
    public virtual ICollection<SafetyTrainingAttendee> SafetyTrainings { get; set; } = new List<SafetyTrainingAttendee>();
}

/// <summary>
/// Günlük puantaj ve devam takip kaydı.
/// </summary>
public class Attendance : BaseEntity
{
    /// <summary>
    /// İlgili çalışan ID.
    /// </summary>
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;

    /// <summary>
    /// Puantajın ait olduğu şantiye ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Puantaj tarihi.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Katılım durumu (Geldi, Gelmedi, İzinli vb.).
    /// </summary>
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Geldi;

    /// <summary>
    /// Fazla mesai süresi (saat).
    /// </summary>
    public decimal OvertimeHours { get; set; } = 0;

    /// <summary>
    /// Açıklama veya not.
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// Personel avans talep ve ödeme kaydı.
/// </summary>
public class Advance : BaseEntity
{
    /// <summary>
    /// Avans talep eden çalışan ID.
    /// </summary>
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;

    /// <summary>
    /// Talep edilen avans tutarı (TL).
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Talep tarihi.
    /// </summary>
    public DateTime RequestDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Onay tarihi (Onaylandıysa).
    /// </summary>
    public DateTime? ApprovalDate { get; set; }

    /// <summary>
    /// Avans onay durumu.
    /// </summary>
    public AdvanceStatus Status { get; set; } = AdvanceStatus.Beklemede;

    /// <summary>
    /// Avans gerekçesi ve notlar.
    /// </summary>
    public string? Description { get; set; }
}
