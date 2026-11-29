using SantiyeYS.Core.Entities.Common;

namespace SantiyeYS.Core.Entities;

/// <summary>
/// Kullanıcı rol tanımı (Yönetici, Şantiye Şefi, Muhasebe, Depo Sorumlusu vb.).
/// </summary>
public class Role : BaseEntity
{
    /// <summary>
    /// Rol adı (Admin, SiteManager, Accountant, WarehouseManager, Engineer).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Rol açıklaması.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Role bağlı kullanıcılar koleksiyonu.
    /// </summary>
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}

/// <summary>
/// Sistem kullanıcısı.
/// </summary>
public class User : BaseEntity
{
    /// <summary>
    /// Giriş kullanıcı adı.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Şifrelenmiş parola özeti (PBKDF2 Hash).
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Şifreleme tuzu (Salt).
    /// </summary>
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>
    /// Kullanıcı tam adı.
    /// </summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// E-posta adresi.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Kullanıcının aktiflik durumu.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Rol yabancı anahtarı.
    /// </summary>
    public int RoleId { get; set; }

    /// <summary>
    /// Kullanıcı rolü.
    /// </summary>
    public virtual Role Role { get; set; } = null!;
}
