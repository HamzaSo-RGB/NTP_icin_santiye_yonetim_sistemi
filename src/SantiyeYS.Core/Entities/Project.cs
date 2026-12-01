using SantiyeYS.Core.Entities.Common;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye / İnşaat projesi varlığı.
/// </summary>
public class Project : BaseEntity
{
    /// <summary>
    /// Proje / Şantiye adı.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Proje kodu (örn: SNT-2026-01).
    /// </summary>
    public string ProjectCode { get; set; } = string.Empty;

    /// <summary>
    /// Şantiye açık adresi ve lokasyonu.
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Şehir / İlçe.
    /// </summary>
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Planlanan başlangıç tarihi.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Planlanan bitiş tarihi.
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Toplam proje bütçesi (TL).
    /// </summary>
    public decimal Budget { get; set; }

    /// <summary>
    /// Şantiye proje durumu.
    /// </summary>
    public ProjectStatus Status { get; set; } = ProjectStatus.Planlama;

    /// <summary>
    /// Proje hakkında genel açıklama ve notlar.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Şantiye yöneticisi / şefi (EmployeeId opsiyonel).
    /// </summary>
    public int? ProjectManagerId { get; set; }
    public virtual Employee? ProjectManager { get; set; }

    // İlişkiler
    public virtual ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    public virtual ICollection<DailyReport> DailyReports { get; set; } = new List<DailyReport>();
    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public virtual ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    public virtual ICollection<ProgressPayment> ProgressPayments { get; set; } = new List<ProgressPayment>();
    public virtual ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
    public virtual ICollection<PurchaseRequest> PurchaseRequests { get; set; } = new List<PurchaseRequest>();
    public virtual ICollection<EquipmentAssignment> EquipmentAssignments { get; set; } = new List<EquipmentAssignment>();
    public virtual ICollection<BudgetItem> BudgetItems { get; set; } = new List<BudgetItem>();
    public virtual ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public virtual ICollection<SafetyIncident> SafetyIncidents { get; set; } = new List<SafetyIncident>();
    public virtual ICollection<QualityInspection> QualityInspections { get; set; } = new List<QualityInspection>();
}

/// <summary>
/// Şantiye iş programı iş paketi ve görevi.
/// </summary>
public class ProjectTask : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu proje ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Görev başlığı / İş kalemi adı.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Detaylı iş tanımı.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Başlangıç tarihi.
    /// </summary>
    public DateTime StartDate { get; set; }

    /// <summary>
    /// Bitiş tarihi.
    /// </summary>
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Yüzde ilerleme oranı (0 - 100).
    /// </summary>
    public int ProgressPercentage { get; set; } = 0;

    /// <summary>
    /// Görev durumu.
    /// </summary>
    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.Baslamadi;

    /// <summary>
    /// Sorumlu personel ID (Opsiyonel).
    /// </summary>
    public int? AssignedEmployeeId { get; set; }
    public virtual Employee? AssignedEmployee { get; set; }

    /// <summary>
    /// Hiyerarşik üst görev (WBS - ParentId).
    /// </summary>
    public int? ParentId { get; set; }
    public virtual ProjectTask? Parent { get; set; }
    public virtual ICollection<ProjectTask> SubTasks { get; set; } = new List<ProjectTask>();

    /// <summary>
    /// Öncül görev (PredecessorId - Bu görev başlamadan önce bitmesi gereken görev).
    /// </summary>
    public int? PredecessorId { get; set; }
    public virtual ProjectTask? Predecessor { get; set; }
    public virtual ICollection<ProjectTask> Successors { get; set; } = new List<ProjectTask>();
}
