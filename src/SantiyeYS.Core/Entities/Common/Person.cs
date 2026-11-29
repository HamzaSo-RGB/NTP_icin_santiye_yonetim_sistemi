namespace SantiyeYS.Core.Entities.Common;

/// <summary>
/// Şahıs bilgilerini barındıran soyut (abstract) temel sınıf.
/// </summary>
public abstract class Person : BaseEntity
{
    /// <summary>
    /// Adı.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Soyadı.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// T.C. Kimlik Numarası.
    /// </summary>
    public string IdentityNumber { get; set; } = string.Empty;

    /// <summary>
    /// Telefon numarası.
    /// </summary>
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>
    /// E-posta adresi.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// İkametgah / açık adresi.
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// Tam isim döndüren yardımcı özellik.
    /// </summary>
    public string FullName => $"{FirstName} {LastName}".Trim();
}
