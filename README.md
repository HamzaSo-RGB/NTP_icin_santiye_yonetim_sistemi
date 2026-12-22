# Şantiye Yönetim Sistemi (SantiyeYS)

Nesne Tabanlı Programlama (NTP) dönem projesi kapsamında geliştirilmiş, kurumsal ölçekte inşaat ve şantiye saha operasyonlarını, bütçesini, insan kaynaklarını, malzeme stoklarını ve taşeron hakedişlerini yöneten masaüstü yönetim yazılımıdır.

---

## 🏗️ Mimari Yapı ve Katmanlar

Uygulama, **Domain-Driven Design (DDD)** prensiplerinden ilham alan 5 katmanlı gevşek bağlı (loosely-coupled) bir mimariye sahiptir:

```
┌──────────────────────────────────────────────────────────┐
│              SantiyeYS.UI (DevExpress WinForms)           │
└────────────────────────────┬─────────────────────────────┘
                             │
                             ▼
┌──────────────────────────────────────────────────────────┐
│              SantiyeYS.Business (İş Mantığı, Servisler)   │
└────────────────────────────┬─────────────────────────────┘
                             │
                             ▼
┌──────────────────────────────────────────────────────────┐
│              SantiyeYS.Data (EF Core, DbContext, UoW)     │
└────────────────────────────┬─────────────────────────────┘
                             │
                             ▼
┌──────────────────────────────────────────────────────────┐
│              SantiyeYS.Core (Domain Modelleri, Enums)     │
└──────────────────────────────────────────────────────────┘
```

1. **`SantiyeYS.Core`**:
   - Varlıklar (Entities), Enum tanımları, sözleşmeler (Interfaces).
   - `BaseEntity`: `Id`, `CreatedAt`, `UpdatedAt`, `IsDeleted` (Soft Delete).
   - `Person` (Soyut Sınıf): `Employee` sınıfı kalıtım alır.
   - `IRepository<T>` ve `IUnitOfWork` sözleşmeleri.
2. **`SantiyeYS.Data`**:
   - `AppDbContext`, Fluent API konfigürasyonları (`IEntityTypeConfiguration`).
   - `GenericRepository<T>` ve `UnitOfWork` implementasyonları.
   - Otomatik Soft Delete Global Query Filter ve `SaveChangesAsync` denetimi.
   - `PBKDF2` (Rfc2898DeriveBytes) parola özetleme altyapısı.
   - Seed verileri ve EF Core Migration'ları.
3. **`SantiyeYS.Business`**:
   - DTO modelleri, servis arayüzleri ve iş kuralları doğrulamaları.
   - `BusinessException` ile Türkçe anlamlı hata yönetimi.
   - Dependency Injection extension metotları (`AddBusinessServices`).
4. **`SantiyeYS.AI`**:
   - Şantiye rapor özetleme, malzeme tahminleme ve karar destek servisleri.
5. **`SantiyeYS.UI`**:
   - DevExpress 26.1 `RibbonForm` modern arayüz bileşenleri.
   - Tema ve renk paleti seçici (WXI, Office 2019 vb.).
   - Modül menü iskeleti ve DI üzerinden form başlatma.
   - **Kural**: UI katmanı doğrudan `DbContext`'e erişmez, yalnızca `Business` servisleri üzerinden haberleşir.

---

## ⚙️ Kullanılan Teknolojiler ve Ön Koşullar

### Sistem Ön Koşulları
Projeyi derleyip çalıştırabilmek için geliştirici makinesinde aşağıdaki bileşenlerin yüklü olması gerekmektedir:
- **.NET SDK**: `10.0.302` (global.json ile kilitlenmiştir)
- **DevExpress WinForms**: Sürüm `26.1` (Unified Component Installer kurulu olmalı, yerel NuGet kaynağı: `C:\Program Files\DevExpress 26.1\Components\System\Components\Packages`)
- **Veritabanı**: SQL Server LocalDB (`(localdb)\mssqllocaldb`) veya SQL Server Express
- **İşletim Sistemi**: Windows 10 / 11

### Temel Kütüphaneler ve Paketler
- **C#**: 13 / .NET 10.0 (`net10.0`, `net10.0-windows`)
- **Entity Framework Core**: `Microsoft.EntityFrameworkCore.SqlServer` (10.0.15)
- **Dependency Injection**: `Microsoft.Extensions.DependencyInjection` (10.0.15)
- **UI Kütüphanesi**: `DevExpress.Win`, `DevExpress.Win.Charts`, `DevExpress.Win.Printing` & `DevExpress.Win.Design` (26.1.6)

---

## 🚀 Kurulum ve Çalıştırma

### 1. Depoyu Klonlama
```bash
git clone <repo-url>
cd NTP_icin_santiye_yonetim_sistemi
```

### 2. Yapılandırma Dosyası
Yerel geliştirme ortamınız için kök dizindeki `appsettings.example.json` dosyasını UI projesindeki `appsettings.Development.json` konumuna kopyalayabilir ve bağlantı dizenizi özelleştirebilirsiniz:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SantiyeYS_Db;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
}
```
*(Not: `appsettings.Development.json` .gitignore içerisindedir ve repoya commit edilemez. API anahtarını bu dosyaya ekleyebilir veya önerilen user-secrets yöntemini kullanabilirsiniz.)*

Gemini anahtarını user-secrets'e eklemek için (gerçek anahtarı terminalinize girin; repoya koymayın):
```bash
dotnet user-secrets set "AiSettings:ApiKey" "<GEMINI_API_KEY>" --project src/SantiyeYS.UI
```
AI anahtarı yalnızca `user-secrets` veya `appsettings.Development.json` kaynağından okunur. Anahtar yoksa uygulama çökmek yerine örnek yanıt veren Fake sağlayıcıyı seçer.

### 3. Paketleri Geri Yükleme ve Çözümü Derleme
```bash
dotnet restore SantiyeYS.slnx
dotnet build SantiyeYS.slnx
```

### 4. Veritabanını Oluşturma ve Tohumlama (Seed Data)
Veritabanını komut satırından oluşturmak için:
```bash
dotnet ef database update --project src/SantiyeYS.Data --startup-project src/SantiyeYS.UI
```
*(Uygulama ilk kez çalıştırıldığında LocalDB erişilebilirse otomatik olarak migration'ları uygular ve seed verilerini aktarır.)*

### 5. Uygulamayı Başlatma
```bash
dotnet run --project src/SantiyeYS.UI
```

---

## 🔐 Faz 2: Kimlik Doğrulama, Yetkilendirme, Ana Kabuk ve Proje Yönetimi

- **Kimlik Doğrulama (`LoginForm` & `AuthService`)**: PBKDF2 (100.000 iterasyon, SHA-256, kullanıcı başına rastgele tuz) ile parola doğrulama; 5 hatalı denemede 15 saniye geçici kilitleme.
- **Oturum ve Rol Bazlı Yetkilendirme (`AppSession` & `AuthorizationService`)**: DI singleton oturum yönetimi; `Admin`, `Proje Müdürü`, `Şantiye Şefi`, `Depocu`, `İSG Uzmanı` rolleri için `Dictionary<RoleType, IReadOnlySet<AppModule>>` modül erişim matrisi. Yetkisiz modüller Ribbon menüde otomatik gizlenir/kısıtlanır.
- **Sekmeli Ana Pencere Kabuğu (`MainRibbonForm` & `BaseModuleControl`)**: `DocumentManager` (`TabbedView`) ile her modül tek sekme olarak açılır; soyut `BaseModuleControl` sınıfından türeyen modüller ortak başlık, yenileme ve hata yönetimi altyapısını paylaşır.
- **Aktif Şantiye Seçici**: Ribbon üst çubuğundaki `LookUpEdit` üzerinden seçilen aktif şantiye `AppSession` içinde tutulur.
- **Merkezi Hata Yönetimi (`ExceptionHandler`)**: `Application.ThreadException` ve `AppDomain.UnhandledException` yakalayıcıları ile `BusinessException` uyarıları kullanıcıya gösterilir; beklenmeyen hatalar kullanıcıya yığın izi gösterilmeden `logs/app-error.log` dosyasına yazılır.
- **Şantiye / Proje Modülü (CRUD)**: `ProjectListControl` (`GridControl`, otomatik filtre satırı, gruplama, arama paneli, renkli durum göstergeleri, Excel'e aktarım) ve `ProjectEditForm` (`LayoutControl` + `DXValidationProvider`). Proje adı benzersizlik, tarih sırası, negatif olmayan bütçe ve bağlı kayıt uyarılı soft delete (`IsDeleted`) kuralları `ProjectService` üzerinde uygulanır.

---

## 📋 Faz 3-A: Görev Yönetimi Servisi (WBS) ve Birim Testleri

- **Görev Servisi (`ITaskService` / `TaskService`)**: Aktif projeye göre görev listeleme, hiyerarşik görev yapısı (`ParentId`), öncül-ardıl bağımlılığı (`PredecessorId`), süre/durum/gecikme günü hesaplamaları (`TaskDto`).
- **İş Kuralları**:
  - Görev adı zorunlu, bitiş >= başlangıç, ilerleme 0–100 arası, alt görev ilk eklemede üst görev tarih aralığı dışına taşamaz, ardıl başlangıcı öncül bitişinden önce olamaz.
  - Döngüsel üst görev veya döngüsel bağımlılık engellenir.
  - **Rollup Hesaplama**: Alt görevi bulunan üst görevlerin tarihleri (`Min(StartDate)`, `Max(EndDate)`) ve süre ağırlıklı ortalama ilerleme yüzdesi otomatik hesaplanır; alt görevler silindiğinde veya güncellendiğinde üst zincir yeniden hesaplanır.
  - **Kademeli Soft Delete**: Üst görev silindiğinde tüm alt görevleri transaction içinde birlikte mantıksal olarak silinir.
  - **Yetki**: Yalnızca `Admin`, `ProjeMuduru` ve `SantiyeSefi` görev yazma/silme işlemi yapabilir.
- **Birim Testleri (`SantiyeYS.Tests`)**: EF Core InMemory ve xUnit ile yazılan 13 birim testi (`TaskServiceTests`) tüm iş kurallarını ve yetkilendirmeyi doğrular. Çalıştırmak için:
  ```bash
  dotnet test SantiyeYS.slnx
  ```

---

## 📊 Faz 3-B: Görev Ağacı ve Gantt Zaman Çizelgesi (UI)

- **Gantt Modülü (`TaskModuleControl`)**: `BaseModuleControl`'den türeyen ve DevExpress `GanttControl` (`DevExpress.Win.Gantt` 26.1.6) kullanan ekran; sol tarafta WBS görev ağacı, sağ tarafta zaman çizelgesi, öncül-ardıl bağımlılık okları ve çubuk içi ilerleme yüzdesi sunar. Gecikmiş görevler kırmızı renkte vurgulanır.
- **Hızlı İlerleme Düzenleme**: Görev ağacı üzerindeki `İlerleme (%)` sütunu `RepositoryItemSpinEdit` (0–100) ile satır içi düzenlenebilir; alt görevi olan üst görevlerde salt okunurdur.
- **Görev Kartı (`TaskEditForm`)**: `LayoutControl` + `DXValidationProvider` ile görev ekleme/düzenleme; üst görev seçiminde kendisi ve alt ağacı otomatik hariç tutulur.
- **Ribbon ve Aktif Şantiye Entegrasyonu**: `Yeni Görev`, `Alt Görev Ekle`, `Düzenle`, `Sil`, `Yenile`, `Tümünü Aç/Kapat`, `Yakınlaştır`, `Uzaklaştır`, `Excel'e Aktar` düğmeleri `MainRibbonForm` üzerinden yönetilir. Aktif şantiye seçili değilse uyarı gösterilir; şantiye değiştiğinde liste otomatik yenilenir. Yetkisiz rollerde yazma düğmeleri devre dışıdır.

---

## 👷 Faz 4-A: Personel, Puantaj, Avans ve Hakediş Hesabı

- **Personel Yönetimi (`IEmployeeService` / `TurkishIdentityValidator`)**: 11 haneli resmi T.C. Kimlik No doğrulaması ve benzersizlik, telefon formatı, yevmiye > 0, gelecek tarih engeli, işten çıkış >= işe giriş, şantiye ve opsiyonel taşeron bağlantısı. İşten çıkış tarihi olan personel pasif sayılır.
- **Puantaj Yönetimi (`IAttendanceService`)**: Aynı personel+gün için tekil kayıt (upsert), gelecek tarih ve pasif personel engeli, fazla mesai 0–12 saat, geçmiş ay kayıtlarında sadece `Admin` ve `ProjeMuduru` yetkisi, tek transaction'da toplu `Geldi` / toplu durum güncelleme ve N+1 sorgusuz aylık personel x gün matrisi (`GetMonthlyMatrixAsync`).
- **Puantaj Arayüzü (`AttendanceModuleControl`)**: Şantiye/ay seçicili personel-gün matrisi, renklendirilmiş durum kısaltmaları, çift tıklamayla durum/mesai düzenleme, toplu gün doldurma, aylık gün/mesai toplamları ve Excel aktarımı. Yetkisiz roller salt okunur görüntüler.
- **Avans Yönetimi (`IAdvanceService`)**: Tutar > 0, gelecek tarih ve pasif personel engeli; ay içi toplam avans mevcut brüt kazancı aşarsa engelleme yerine onay uyarısı (`AdvanceOperationResultDto`) döndürür.
- **Avans Arayüzü (`AdvanceControl`)**: Aktif şantiyeye göre avans listesi, yetkili kullanıcı için ekleme/silme ve Excel aktarımı. Brüt kazanç aşımında kullanıcıdan "Yine de kaydet" onayı alınır.
- **Hakediş Özeti (`PayrollSummaryControl`)**: Aktif şantiye ve aya göre personel başına çalışılan gün, mesai, brüt, avans ve net tutarları; toplam satırı ve Excel aktarımı.
- **Hakediş Stratejisi (`IPayrollService` / `IPayrollCalculator`)**: Strateji deseni ile `DailyWagePayrollCalculator` (günlük yevmiye + %50 zamlı fazla mesai - avanslar) ve `MonthlyFixedPayrollCalculator` (aylık sabit maaş) hesaplamaları.
- **Yetkilendirme**: Personel ve avans yazma işlemleri `Admin` / `ProjeMuduru`; puantaj işlemleri `Admin` / `ProjeMuduru` / `SantiyeSefi` yetkisindedir.

---

## 🏗️ Faz 5-A: Taşeron, Sözleşme ve Hakediş Yönetimi

- **Taşeron Yönetimi (`ISubcontractorService` / `TurkishTaxNumberValidator`)**: Firma adı ve 10 haneli resmi Vergi Kimlik No doğrulaması ile benzersizlik kontrolü; aktif sözleşmesi veya personeli olan taşeron silinmez, pasife alınır.
- **Sözleşme ve Poz Kalemleri (`IContractService`)**: `Contract` ve `ContractItem` (poz no, tanım, birim, miktar, birim fiyat); toplam sözleşme bedeli kalemlerden otomatik hesaplanır. Onaylı hakedişi olan aktif sözleşmenin kalemleri silinemez ve birim fiyatı değiştirilemez.
- **Hakediş ve Kesinti Stratejisi (`IProgressPaymentService` / `IDeductionRule`)**:
  - Sözleşme bazlı kümülatif metraj takibi (aşım ve geriye gidiş engeli).
  - Durum akışı: `Taslak -> İncelemede -> Onaylandı -> Ödendi` (geri dönüş yalnızca `İncelemede -> Taslak`).
  - `IDeductionRule` stratejileri: Teminat Kesintisi, Avans Mahsubu, Damga Vergisi (binde 9,48), opsiyonel Stopaj ve KDV (%20). Tüm oranlar `ProgressPaymentRates` sınıfında toplanmıştır *(örnek oranlardır, yürürlükteki mevzuata göre güncellenmelidir)*.
  - Yetki: `Admin` ve `ProjeMuduru` onaylar/ödendi işaretler; `SantiyeSefi` taslak oluşturup metraj girebilir.
- **Modül Arayüzleri**: Taşeron listesi, sözleşme ve alt poz kalemleri, hakediş kümülatif metrajı, kesinti/net özeti ve duruma göre iş akışı düğmeleri Ribbon üzerinden açılır. Ekranlar servis katmanını kullanır; yetkisiz işlemler devre dışı bırakılır ve her modül tek sekme olarak açılır.

## 📦 Faz 5-B: Malzeme, Depo ve Stok Yönetimi

- **Malzeme ve Depo Servisleri**: `IMaterialService`, `IWarehouseService` ve `IStockService` üzerinden malzeme/depo CRUD, stok hareketi ve depo bazlı anlık stok bakiyesi sunulur. Referanslı malzeme ve hareketi olan depolar silinemez.
- **Stok İş Kuralları**: Miktar pozitif olmalı; çıkış ve transfer mevcut stoğu aşamaz; transfer kaynak ve hedef depoları farklı olmalı ve aynı şantiyede bulunmalıdır. Yazma işlemleri Admin, Proje Müdürü ve Depocu rollerine açıktır.
- **Arayüz**: Malzeme kataloğu, depo yönetimi ve depo bazlı stok durumu/hareket ekranları; filtre, arama, gruplama ve Excel aktarımı içerir. Minimum stok altı bakiyeler kırmızı vurgulanır. Ribbon, Depocu rolünde de görünür.
- **Seed**: Katalog, depolar ve örnek stok hareketleri tablo bazında boşsa yüklenir; depo kayıtları stok hareketlerinden önce kaydedilir.

## 🛒 Faz 5-C: Satın Alma ve Teslim Alma

- **Servisler**: `ISupplierService`, `IPurchaseRequestService` ve `IPurchaseOrderService`; tedarikçi CRUD, talep durumu geçişleri, onaylı talebi siparişe dönüştürme ve kısmi teslimatı yönetir.
- **Talep Akışı**: `Taslak -> Onay Bekliyor -> Onaylandı/Reddedildi`; yalnızca onaylanmış talep siparişe çevrilebilir. Geçersiz geçişler `BusinessException` üretir.
- **Sipariş ve Teslimat**: Sipariş durumu açık, kısmen teslim, tamamlandı veya iptal olabilir. Teslim miktarı sipariş miktarını aşamaz; her teslimat depo ve proje bağlantılı otomatik stok giriş hareketi oluşturur.
- **Tedarikçi Doğrulama**: Girilen vergi numarası mevcut `TurkishTaxNumberValidator` ile doğrulanır; sipariş ilişkisi bulunan tedarikçi silinemez.
- **Arayüz ve Seed**: Talepler ve sipariş modülleri Ribbon üzerinden açılır; sipariş ekranından teslim alma ve tedarikçi yönetimi pencerelerine erişilir. Tablolar filtre, arama, gruplama ve Excel aktarımı sunar. Seed'de 4 tedarikçi, 5 talep, 3 sipariş ve bir kısmi teslimat bulunur.

---

## 🔑 Demo Kullanıcı Giriş Bilgileri

Tüm demo kullanıcıların parolaları **PBKDF2** algoritması ile hash'lenmiş ve tuzlanmıştır (salt). Veritabanında hiçbir parola düz metin olarak tutulmaz.

| Kullanıcı Adı | Adı Soyadı | Rol | Yetki Özeti | Demo Parolası |
| :--- | :--- | :--- | :--- | :--- |
| `admin` | Ahmet Yılmaz | Admin | Tüm modüller + Proje CRUD + Sistem Ayarları | `Admin123!` |
| `mudur_elif` | Elif Karahan | Proje Müdürü | Sistem Ayarları hariç tüm modüller + Proje CRUD | `Admin123!` |
| `sefi_mehmet` | Mehmet Demir | Şantiye Şefi | Saha operasyonları, İK, Ekipman, İSG (Proje salt okunur) | `Admin123!` |
| `depo_can` | Can Öztürk | Depocu | Depo, Stok, Satın Alma (Proje salt okunur) | `Admin123!` |
| `isg_zeynep` | Zeynep Çelik | İSG Uzmanı | İSG, Kalite, İK (Proje salt okunur) | `Admin123!` |

---

## 📁 Çözüm Dizin Yapısı

```
NTP_icin_santiye_yonetim_sistemi/
├── src/
│   ├── SantiyeYS.Core/             # Temel Domain Entityleri, Enumlar, Arayüzler
│   │   ├── Entities/               # BaseEntity, Person, Project, Employee vb.
│   │   ├── Enums/                  # Durum ve Tip enumları
│   │   └── Interfaces/             # IRepository, IUnitOfWork
│   ├── SantiyeYS.Data/             # Veri Erişim Katmanı
│   │   ├── Context/                # AppDbContext, AppDbContextFactory
│   │   ├── Configurations/         # Fluent API (IEntityTypeConfiguration)
│   │   ├── Migrations/             # EF Core Migration dosyaları
│   │   ├── Repositories/           # GenericRepository, UnitOfWork
│   │   ├── Security/               # PBKDF2 PasswordHasher
│   │   └── Seed/                   # DataSeeder (Şantiye, Personel, Malzeme vb.)
│   ├── SantiyeYS.Business/         # İş Mantığı ve Servisler
│   │   ├── DTOs/                   # Veri aktarım nesneleri
│   │   ├── Exceptions/             # BusinessException (Türkçe iş kuralı hataları)
│   │   ├── Services/               # ProjectService, EmployeeService, StockService vb.
│   │   └── DependencyInjection.cs  # DI kayıt uzantıları
│   ├── SantiyeYS.AI/               # Karar Destek ve LLM Modülü
│   └── SantiyeYS.UI/               # DevExpress WinForms (.NET 10)
│       ├── Forms/                  # MainRibbonForm ve kullanıcı kontrolleri
│       ├── appsettings.json        # Yapılandırma
│       └── Program.cs              # DI ve uygulama başlangıç noktası
├── appsettings.example.json        # Bağlantı ve API şablonu
├── AGENTS.md                       # Geliştirici ve Agent Mimari İlkeleri
├── README.md                       # Proje tanıtım ve rehberi
├── global.json                     # .NET SDK 10.0.302 sabitlemesi
└── SantiyeYS.slnx                  # .NET 10 Solution Dosyası
```

---

## 📆 Modül 6: Günlük Şantiye Raporu

`IDailyReportService` proje ve tarih başına tek rapor, gelecek tarih engeli ve Admin/Proje Müdürü/Şantiye Şefi yazma yetkisi uygular. Rapor; hava durumu, sıcaklık, işçi sayısı, yapılan işler, sorunlar ve İSG notlarını içerir. Fotoğraflar `.jpg`, `.jpeg` veya `.png` biçiminde, en fazla 5 MB olacak şekilde uygulama dizinindeki `uploads/` klasörüne kopyalanır; veritabanında göreli dosya yolu saklanır. Seed verisi fotoğrafsız 10 örnek günlük rapor ekler.

## 🤖 Modül 7: Yapay Zeka

- Gemini REST istemcisi ve anahtar bulunmadığında çalışan `FakeAiService` DI üzerinden seçilir. Günlük rapor taslağı düzenlenebilir; görev ekranında gecikme riski yorumu ve şantiye asistanı bulunur.
- Asistan yalnızca önceden tanımlı salt-okunur fonksiyonları (kritik stok, geciken görev, aylık hakediş, açık sipariş ve aktif personel sayısı) seçebilir; ham SQL üretmez veya çalıştırmaz.
- T.C. kimlik numarası ve telefon kalıpları AI isteğinden ve sohbet kaydından önce maskelenir. API anahtarı repoda tutulmaz.

## 📊 Modül 8: Dashboard ve Raporlar

Dashboard sekmesi aktif şantiye için aktif personel, aylık puantaj günü, geciken görev, kritik stok, açık sipariş ve aylık hakediş KPI'larını; görev durumu pasta grafiğini ve aylık hakediş çubuk grafiğini gösterir. Hakediş, stok ve sözleşme özetleri DevExpress yazdırma/dışa aktarma altyapısı ile PDF veya Excel olarak alınabilir; başlık ve oluşturulma tarihi raporda yer alır.

## 🧹 Modül 9: Arayüz Cilalama

Henüz uygulanmamış ekipman, bütçe/gider, İSG, kalite ve kullanıcı yönetimi Ribbon komutları devre dışı ve “Yakında” etiketiyle gösterilir. Tema ve renk paleti seçimi DevExpress Ribbon kontrolleriyle sunulur. Boş şantiye seçimlerinde kullanıcıya Türkçe açıklama gösterilir.

## 🧩 Özellikler ve OOP Kullanımı

- **Özellikler:** Proje/görev yönetimi, personel ve puantaj, avans ve hakediş, taşeron/sözleşme, stok/satın alma, günlük rapor/fotoğraf, Gemini/Fake AI, dashboard ve çok biçimli rapor dışa aktarma.
- **AI notu:** Yapay zeka hem geliştirme sürecinde hem de uygulamanın çalışma zamanında kullanıldı.

| OOP kavramı | Kullanıldığı yer | Açıklama |
|---|---|---|
| Kapsülleme | `BaseEntity`, `AppSession` | Domain durumu ve oturum değişiklikleri kontrollü API'lerle yönetilir. |
| Kalıtım | `Person` → `Employee`, `BaseModuleControl` → modül kontrolleri | Ortak alan ve davranışlar temel türlerden devralınır. |
| Soyutlama | `IRepository<T>`, `IUnitOfWork`, `IDailyReportService`, `IAiService`, `IReportExporter` | Katmanlar somut uygulamalardan bağımsız sözleşmelerle konuşur. |
| Çok biçimlilik | `IPayrollCalculator`, `IDeductionRule`, `IAiService`, `IReportExporter` | Aynı sözleşme farklı hesaplayıcı, AI sağlayıcısı veya çıktı biçimiyle uygulanır. |

**Test/seed notu:** Uygulama başlangıcı ve seed doğrulaması için SQL Server LocalDB (`(localdb)\\mssqllocaldb`) veya SQL Server Express gerekir. İzole mevcut birim testleri ayrıca EF Core InMemory kullanabilir.
