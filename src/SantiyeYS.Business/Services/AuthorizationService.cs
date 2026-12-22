using SantiyeYS.Core.Enums;

namespace SantiyeYS.Business.Services;

/// <summary>
/// Rol bazlı modül ve işlem yetkilendirme sözleşmesi.
/// </summary>
public interface IAuthorizationService
{
    /// <summary>
    /// Belirtilen rolün ilgili modüle erişim yetkisi olup olmadığını döner.
    /// </summary>
    bool HasModuleAccess(RoleType role, AppModule module);

    /// <summary>
    /// Belirtilen rolün erişebildiği tüm modülleri döner.
    /// </summary>
    IReadOnlySet<AppModule> GetAllowedModules(RoleType role);

    /// <summary>
    /// Belirtilen rolün proje/şantiye ekleme, düzenleme ve silme yetkisi olup olmadığını döner.
    /// </summary>
    bool CanManageProjects(RoleType role);

    /// <summary>
    /// Belirtilen rolün görev/iş programı ekleme, düzenleme ve silme yetkisi olup olmadığını döner.
    /// </summary>
    bool CanManageTasks(RoleType role);

    /// <summary>
    /// Belirtilen rolün personel ve avans yönetimi yetkisi olup olmadığını döner (Admin ve Proje Müdürü).
    /// </summary>
    bool CanManageEmployeesAndAdvances(RoleType role);

    /// <summary>
    /// Belirtilen rolün taşeron ve sözleşme yönetimi yetkisi olup olmadığını döner.
    /// </summary>
    bool CanManageSubcontractorsAndContracts(RoleType role);

    /// <summary>
    /// Belirtilen rolün malzeme, depo ve stok yönetimi yetkisi olup olmadığını döner.
    /// </summary>
    bool CanManageInventory(RoleType role);

    /// <summary>
    /// Belirtilen rolün satın alma taleplerini onaylama/reddetme yetkisini döner.
    /// </summary>
    bool CanApprovePurchaseRequests(RoleType role);

    /// <summary>
    /// Belirtilen rolün puantaj girişi/güncelleme yetkisi olup olmadığını döner (Admin, Proje Müdürü, Şantiye Şefi).
    /// </summary>
    bool CanManageAttendance(RoleType role);

    /// <summary>
    /// Günlük rapor yazma yetkisini döner.
    /// </summary>
    bool CanManageDailyReports(RoleType role);

    /// <summary>
    /// Hakediş taslağı oluşturma ve metraj girme yetkisi (Admin, Proje Müdürü, Şantiye Şefi).
    /// </summary>
    bool CanCreateOrEditProgressPayment(RoleType role);

    /// <summary>
    /// Hakediş onaylama ve ödendi işaretleme yetkisi (Admin, Proje Müdürü).
    /// </summary>
    bool CanApproveOrPayProgressPayment(RoleType role);

    /// <summary>
    /// Veritabanı rol adını RoleType enum değerine dönüştürür.
    /// </summary>
    RoleType ParseRole(string roleName);

    /// <summary>
    /// Rol tipinin Türkçe görünen adını döner.
    /// </summary>
    string GetRoleDisplayName(RoleType role);
}

/// <summary>
/// Rol -> izinli modüller eşlemesini yöneten yetkilendirme servisi.
/// </summary>
public class AuthorizationService : IAuthorizationService
{
    private static readonly Dictionary<RoleType, IReadOnlySet<AppModule>> RoleModuleMap = new()
    {
        [RoleType.Admin] = new HashSet<AppModule>(Enum.GetValues<AppModule>()),
        [RoleType.ProjeMuduru] = new HashSet<AppModule>
        {
            AppModule.Home,
            AppModule.Projects,
            AppModule.TasksAndReports,
            AppModule.HumanResources,
            AppModule.Subcontractors,
            AppModule.InventoryAndProcurement,
            AppModule.Equipment,
            AppModule.SafetyAndQuality,
            AppModule.Finance,
            AppModule.AiAssistant
        },
        [RoleType.SantiyeSefi] = new HashSet<AppModule>
        {
            AppModule.Home,
            AppModule.Projects,
            AppModule.TasksAndReports,
            AppModule.HumanResources,
            AppModule.Subcontractors,
            AppModule.Equipment,
            AppModule.SafetyAndQuality,
            AppModule.AiAssistant
        },
        [RoleType.Depocu] = new HashSet<AppModule>
        {
            AppModule.Home,
            AppModule.Projects,
            AppModule.InventoryAndProcurement
        },
        [RoleType.IsgUzmani] = new HashSet<AppModule>
        {
            AppModule.Home,
            AppModule.Projects,
            AppModule.HumanResources,
            AppModule.SafetyAndQuality
        }
    };

    /// <inheritdoc />
    public bool HasModuleAccess(RoleType role, AppModule module)
    {
        return RoleModuleMap.TryGetValue(role, out var modules) && modules.Contains(module);
    }

    /// <inheritdoc />
    public IReadOnlySet<AppModule> GetAllowedModules(RoleType role)
    {
        return RoleModuleMap.TryGetValue(role, out var modules)
            ? modules
            : new HashSet<AppModule>();
    }

    /// <inheritdoc />
    public bool CanManageProjects(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru;
    }

    /// <inheritdoc />
    public bool CanManageTasks(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru or RoleType.SantiyeSefi;
    }

    /// <inheritdoc />
    public bool CanManageEmployeesAndAdvances(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru;
    }

    /// <inheritdoc />
    public bool CanManageSubcontractorsAndContracts(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru;
    }

    /// <inheritdoc />
    public bool CanManageInventory(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru or RoleType.Depocu;
    }

    /// <inheritdoc />
    public bool CanApprovePurchaseRequests(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru;
    }

    /// <inheritdoc />
    public bool CanManageAttendance(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru or RoleType.SantiyeSefi;
    }

    /// <inheritdoc />
    public bool CanManageDailyReports(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru or RoleType.SantiyeSefi;
    }

    /// <inheritdoc />
    public bool CanCreateOrEditProgressPayment(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru or RoleType.SantiyeSefi;
    }

    /// <inheritdoc />
    public bool CanApproveOrPayProgressPayment(RoleType role)
    {
        return role is RoleType.Admin or RoleType.ProjeMuduru;
    }

    /// <inheritdoc />
    public RoleType ParseRole(string roleName)
    {
        if (Enum.TryParse<RoleType>(roleName, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        return roleName.Trim().ToLowerInvariant() switch
        {
            "proje müdürü" or "projemuduru" => RoleType.ProjeMuduru,
            "şantiye şefi" or "santiyesefi" => RoleType.SantiyeSefi,
            "depocu" or "deposorumlusu" => RoleType.Depocu,
            "isg uzmanı" or "isguzmani" => RoleType.IsgUzmani,
            _ => RoleType.SantiyeSefi
        };
    }

    /// <inheritdoc />
    public string GetRoleDisplayName(RoleType role)
    {
        return role switch
        {
            RoleType.Admin => "Admin",
            RoleType.ProjeMuduru => "Proje Müdürü",
            RoleType.SantiyeSefi => "Şantiye Şefi",
            RoleType.Depocu => "Depocu",
            RoleType.IsgUzmani => "İSG Uzmanı",
            _ => role.ToString()
        };
    }
}
