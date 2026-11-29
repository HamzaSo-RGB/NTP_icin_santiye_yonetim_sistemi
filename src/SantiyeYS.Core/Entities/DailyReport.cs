using SantiyeYS.Core.Entities.Common;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiye günlük faaliyet ve durum raporu.
/// </summary>
public class DailyReport : BaseEntity
{
    /// <summary>
    /// Raporun ait olduğu şantiye ID.
    /// </summary>
    public int ProjectId { get; set; }
    public virtual Project Project { get; set; } = null!;

    /// <summary>
    /// Rapor tarihi.
    /// </summary>
    public DateTime ReportDate { get; set; }

    /// <summary>
    /// Hava durumu (Güneşli, Yağmurlu, Karlı, Fırtınalı vb.).
    /// </summary>
    public string WeatherCondition { get; set; } = string.Empty;

    /// <summary>
    /// Sıcaklık derecesi (°C).
    /// </summary>
    public decimal Temperature { get; set; }

    /// <summary>
    /// Sahada çalışan toplam işçi sayısı.
    /// </summary>
    public int TotalWorkersCount { get; set; }

    /// <summary>
    /// Gün içerisinde yapılan imalat ve çalışmalar.
    /// </summary>
    public string WorkDoneSummary { get; set; } = string.Empty;

    /// <summary>
    /// Karşılaşılan engeller, sorunlar ve gecikmeler.
    /// </summary>
    public string? IssuesAndBlockers { get; set; }

    /// <summary>
    /// İSG ve güvenlik notları.
    /// </summary>
    public string? SafetyNotes { get; set; }

    /// <summary>
    /// Raporu hazırlayan kullanıcı ID.
    /// </summary>
    public int PreparedByUserId { get; set; }
    public virtual User PreparedByUser { get; set; } = null!;

    /// <summary>
    /// Günlük rapora eklenen şantiye fotoğrafları.
    /// </summary>
    public virtual ICollection<DailyReportPhoto> Photos { get; set; } = new List<DailyReportPhoto>();
}

/// <summary>
/// Günlük şantiye raporuna eklenen saha fotoğrafı.
/// </summary>
public class DailyReportPhoto : BaseEntity
{
    /// <summary>
    /// Bağlı olduğu günlük rapor ID.
    /// </summary>
    public int DailyReportId { get; set; }
    public virtual DailyReport DailyReport { get; set; } = null!;

    /// <summary>
    /// Fotoğraf dosya yolu veya adı.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Fotoğraf açıklaması / çekildiği mahal.
    /// </summary>
    public string? Caption { get; set; }

    /// <summary>
    /// Çekim zamanı.
    /// </summary>
    public DateTime TakenAt { get; set; } = DateTime.UtcNow;
}
