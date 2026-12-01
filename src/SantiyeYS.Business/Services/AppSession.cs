using SantiyeYS.Business.DTOs;
using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Oturum açan kullanıcı, rol ve aktif seçili şantiye bilgisini tutan sözleşme.
/// </summary>
public interface ISessionContext
{
    /// <summary>
    /// Oturum açmış kullanıcı bilgisi.
    /// </summary>
    UserDto? CurrentUser { get; }

    /// <summary>
    /// Oturum açmış kullanıcının rol tipi.
    /// </summary>
    RoleType? CurrentRole { get; }

    /// <summary>
    /// Kullanıcının oturum açıp açmadığı.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Ribbon üzerinden seçilen aktif şantiye ID'si (Tümü için null).
    /// </summary>
    int? ActiveProjectId { get; }

    /// <summary>
    /// Ribbon üzerinden seçilen aktif şantiye adı.
    /// </summary>
    string? ActiveProjectName { get; }

    /// <summary>
    /// Oturum kullanıcısı değiştiğinde tetiklenir.
    /// </summary>
    event EventHandler? SessionChanged;

    /// <summary>
    /// Aktif şantiye seçimi değiştiğinde tetiklenir.
    /// </summary>
    event EventHandler? ActiveProjectChanged;

    /// <summary>
    /// Oturum açan kullanıcıyı ayarlar.
    /// </summary>
    void SetUser(UserDto user);

    /// <summary>
    /// Aktif seçili şantiyeyi günceller.
    /// </summary>
    void SetActiveProject(int? projectId, string? projectName);

    /// <summary>
    /// Oturumu ve aktif şantiye seçimini temizler.
    /// </summary>
    void Clear();
}

/// <summary>
/// Uygulama genelinde singleton olarak yaşayan oturum yöneticisi.
/// </summary>
public class AppSession : ISessionContext
{
    public UserDto? CurrentUser { get; private set; }
    public RoleType? CurrentRole => CurrentUser?.RoleType;
    public bool IsAuthenticated => CurrentUser != null;
    public int? ActiveProjectId { get; private set; }
    public string? ActiveProjectName { get; private set; }

    public event EventHandler? SessionChanged;
    public event EventHandler? ActiveProjectChanged;

    /// <inheritdoc />
    public void SetUser(UserDto user)
    {
        CurrentUser = user ?? throw new ArgumentNullException(nameof(user));
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void SetActiveProject(int? projectId, string? projectName)
    {
        if (ActiveProjectId == projectId && ActiveProjectName == projectName)
        {
            return;
        }

        ActiveProjectId = projectId;
        ActiveProjectName = projectName;
        ActiveProjectChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Clear()
    {
        CurrentUser = null;
        ActiveProjectId = null;
        ActiveProjectName = null;
        SessionChanged?.Invoke(this, EventArgs.Empty);
        ActiveProjectChanged?.Invoke(this, EventArgs.Empty);
    }
}
