using SantiyeYS.Core.Entities.Common;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Şantiyeye ait çizim, şartname, hakediş veya ruhsat evrakı.
/// </summary>
public class Document : BaseEntity
{
    /// <summary>
    /// Belge başlığı veya adı.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Fiziksel veya bulut dosya yolu.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>
    /// Dosya uzantısı (.pdf, .dwg, .docx, .xlsx, .jpg vb.).
    /// </summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>
    /// Dosya boyutu (Byte).
    /// </summary>
    public long FileSizeBytes { get; set; }

    /// <summary>
    /// İlgili varlık tipi (örn: "Project", "Contract", "DailyReport").
    /// </summary>
    public string? RelatedEntityType { get; set; }

    /// <summary>
    /// İlgili varlığın ID'si.
    /// </summary>
    public int? RelatedEntityId { get; set; }

    /// <summary>
    /// Belgeyi yükleyen kullanıcı ID (Opsiyonel).
    /// </summary>
    public int? UploadedByUserId { get; set; }
    public virtual User? UploadedByUser { get; set; }

    /// <summary>
    /// Belge açıklaması veya revizyon notu.
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// Sistemde gerçekleşen kritik veri değişiklikleri ve kullanıcı eylemleri günlüğü (Audit Log).
/// </summary>
public class AuditLog : BaseEntity
{
    /// <summary>
    /// İşlemi yapan kullanıcı ID (Sistem içi ise null olabilir).
    /// </summary>
    public int? UserId { get; set; }
    public virtual User? User { get; set; }

    /// <summary>
    /// Yapılan eylem tipi (Create, Update, Delete, Login vb.).
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Etkilenen varlık adı (örn: Project, Employee, Material).
    /// </summary>
    public string EntityName { get; set; } = string.Empty;

    /// <summary>
    /// Etkilenen kaydın birincil anahtarı.
    /// </summary>
    public string? EntityId { get; set; }

    /// <summary>
    /// Değişiklik öncesi veri (JSON formatında).
    /// </summary>
    public string? OldValues { get; set; }

    /// <summary>
    /// Değişiklik sonrası veri (JSON formatında).
    /// </summary>
    public string? NewValues { get; set; }

    /// <summary>
    /// İşlemin yapıldığı IP adresi veya istemci adı.
    /// </summary>
    public string? IpAddress { get; set; }
}

/// <summary>
/// Yapay zeka asistanı ile yapılan şantiye analiz ve sohbet logları.
/// </summary>
public class AiChatLog : BaseEntity
{
    /// <summary>
    /// Sohbeti başlatan kullanıcı ID (Opsiyonel).
    /// </summary>
    public int? UserId { get; set; }
    public virtual User? User { get; set; }

    /// <summary>
    /// Sohbetin ait olduğu şantiye.
    /// </summary>
    public int? ProjectId { get; set; }

    /// <summary>
    /// Kullanıcının sorduğu soru veya gönderdiği girdi (Prompt).
    /// </summary>
    public string Prompt { get; set; } = string.Empty;

    /// <summary>
    /// Yapay zeka modelinin ürettiği yanıt (Response).
    /// </summary>
    public string Response { get; set; } = string.Empty;

    /// <summary>
    /// Kullanılan yaklaşık token sayısı.
    /// </summary>
    public int TokenCount { get; set; } = 0;

    /// <summary>
    /// Yanıt duygu veya risk tonu (Pozitif, Nötr, Uyarı, Kritik).
    /// </summary>
    public string? Sentiment { get; set; }
}
