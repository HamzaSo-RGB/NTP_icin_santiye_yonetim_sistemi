namespace SantiyeYS.Core.Enums;

/// <summary>
/// Sistem kullanıcı rol tipleri.
/// </summary>
public enum RoleType
{
    Admin = 1,
    ProjeMuduru = 2,
    SantiyeSefi = 3,
    Depocu = 4,
    IsgUzmani = 5
}

/// <summary>
/// Uygulama modülleri (yetkilendirme ve sekme yönetimi için).
/// </summary>
public enum AppModule
{
    Home = 1,
    Projects = 2,
    TasksAndReports = 3,
    HumanResources = 4,
    Subcontractors = 5,
    InventoryAndProcurement = 6,
    Equipment = 7,
    SafetyAndQuality = 8,
    Finance = 9,
    AiAssistant = 10,
    SystemSettings = 11
}

/// <summary>
/// Şantiye proje durumu.
/// </summary>
public enum ProjectStatus
{
    Planlama = 1,
    DevamEdiyor = 2,
    Askida = 3,
    Tamamlandi = 4,
    Iptal = 5
}

/// <summary>
/// Görev/İş kalemi durumu.
/// </summary>
public enum ProjectTaskStatus
{
    Baslamadi = 1,
    DevamEdiyor = 2,
    Tamamlandi = 3,
    Engellendi = 4
}

/// <summary>
/// Personel puantaj/katılım durumu.
/// </summary>
public enum AttendanceStatus
{
    Geldi = 1,
    Gelmedi = 2,
    Mazeretli = 3,
    YillikIzin = 4,
    Raporlu = 5,
    HaftaTatili = 6,
    YarimGun = 7,
    Izinli = 8,
    ResmiTatil = 9
}

/// <summary>
/// Avans talep ve onay durumu.
/// </summary>
public enum AdvanceStatus
{
    Beklemede = 1,
    Onaylandi = 2,
    Reddedildi = 3,
    Odendi = 4
}

/// <summary>
/// Taşeron sözleşme durumu.
/// </summary>
public enum ContractStatus
{
    Taslak = 1,
    Yururlukte = 2,
    Tamamlandi = 3,
    Feshedildi = 4
}

/// <summary>
/// Hakediş onay ve ödeme durumu.
/// </summary>
public enum ProgressPaymentStatus
{
    Taslak = 1,
    Incelemede = 2,
    Onaylandi = 3,
    Odendi = 4,
    Reddedildi = 5
}

/// <summary>
/// Malzeme kategorisi.
/// </summary>
public enum MaterialCategory
{
    KabaYapi = 1,
    InceYapi = 2,
    Elektrik = 3,
    MekanikTesisat = 4,
    Yalitim = 5,
    DemirCelik = 6,
    Kimyasal = 7,
    Diger = 8
}

/// <summary>
/// Malzeme ölçü birimi.
/// </summary>
public enum MaterialUnit
{
    Adet = 1,
    Kilogram = 2,
    Ton = 3,
    Metre = 4,
    Metrekare = 5,
    Metrekup = 6,
    Torba = 7,
    Litre = 8
}

/// <summary>
/// Stok hareket tipi.
/// </summary>
public enum StockMovementType
{
    Giris = 1,
    Cikis = 2,
    Transfer = 3,
    Iade = 4
}

/// <summary>
/// Satın alma talebi onay durumu.
/// </summary>
public enum PurchaseRequestStatus
{
    Taslak = 0,
    Beklemede = 1,
    Onaylandi = 2,
    Reddedildi = 3,
    SipariseDonustu = 4
}

/// <summary>
/// Satın alma sipariş durumu.
/// </summary>
public enum PurchaseOrderStatus
{
    Taslak = 1,
    TedarikciyeGonderildi = 2,
    KismiTeslim = 3,
    Tamamlandi = 4,
    Iptal = 5
}

/// <summary>
/// Şantiye ekipman/iş makinesi çalışma durumu.
/// </summary>
public enum EquipmentStatus
{
    Musait = 1,
    SahadaCalisiyor = 2,
    Bakimda = 3,
    Arizali = 4,
    HizmetDisi = 5
}

/// <summary>
/// İSG olay ve kaza ağırlık derecesi.
/// </summary>
public enum IncidentSeverity
{
    RamakKala = 1,
    HafifYaralanma = 2,
    Orta = 3,
    AgirYaralanma = 4,
    Olumlu = 5
}

/// <summary>
/// Kalite denetim sonuç durumu.
/// </summary>
public enum InspectionStatus
{
    Uygun = 1,
    SartliUygun = 2,
    UygunDegil = 3
}

/// <summary>
/// Eksik/Kusur (Punch List) önem derecesi.
/// </summary>
public enum PunchItemSeverity
{
    Dusuk = 1,
    Orta = 2,
    Yuksek = 3,
    Kritik = 4
}

/// <summary>
/// Proje harcama ve gider kategorisi.
/// </summary>
public enum ExpenseCategory
{
    Malzeme = 1,
    Iscilik = 2,
    Taseron = 3,
    EkipmanKira = 4,
    Yakit = 5,
    ResmiHarclar = 6,
    KonaklamaYemek = 7,
    GenelGider = 8
}
