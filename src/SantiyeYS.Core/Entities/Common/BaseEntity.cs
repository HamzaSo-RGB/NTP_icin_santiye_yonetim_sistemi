namespace SantiyeYS.Core.Entities.Common;

/// <summary>
/// Tüm veritabanı varlıkları için ortak temel sınıf.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Birincil anahtar (Primary Key).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Kaydın oluşturulma zamanı.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Kaydın son güncellenme zamanı.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Mantıksal silinme durumu (Soft Delete).
    /// </summary>
    public bool IsDeleted { get; set; } = false;
}
