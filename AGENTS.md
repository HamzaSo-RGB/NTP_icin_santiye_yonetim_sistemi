# Geliştirici & Agent Mimari İlkeleri (AGENTS.md)

Bu belge, **Şantiye Yönetim Sistemi (SantiyeYS)** projesinde kod yazacak tüm geliştiriciler ve yapay zeka ajanları için bağlayıcı mimari ve operasyonel kuralları tanımlar.

---

## 1. Mimari Prensipler ve Katman Sorumlulukları

Proje, katmanlı mimari (N-Tier Architecture) ve Domain-Driven Design (DDD) esintili modüler bir yaklaşımla geliştirilmektedir. Katmanlar arasındaki bağımlılık yönü kesinlikle tek yönlüdür:

```
SantiyeYS.UI  ──>  SantiyeYS.Business  ──>  SantiyeYS.Data  ──>  SantiyeYS.Core
      │                                                               ▲
      └─────────────────────> SantiyeYS.AI ───────────────────────────┘
```

### Katman Sorumlulukları
1. **SantiyeYS.Core**:
   - Dış bağımlılığı (EF Core, UI vb.) olmayan, tamamen saf C# domain katmanıdır.
   - Domain Entity'leri, Enum'lar, `BaseEntity`, `Person` gibi temel sınıflar, `IRepository<T>` ve `IUnitOfWork` gibi arayüz sözleşmelerini barındırır.
2. **SantiyeYS.Data**:
   - `AppDbContext`, EntityTypeConfiguration (Fluent API) tanımları, EF Core Migration'ları ve Seed verilerini içerir.
   - `GenericRepository<T>` ve `UnitOfWork` somut implementasyonlarını barındırır.
3. **SantiyeYS.Business**:
   - İş kuralları, doğrulama (validation), DTO'lar, servis arayüzleri ve implementasyonlarını barındırır.
   - `BusinessException` fırlatarak geçersiz iş akışlarını durdurur.
   - UI katmanının ihtiyaç duyduğu DI servis kayıt uzantılarını (`ServiceCollectionExtensions`) sunar.
4. **SantiyeYS.AI**:
   - Şantiye rapor özetleme, malzeme tahminleme, risk analizi gibi LLM ve akıllı karar destek mekanizmalarını barındırır.
5. **SantiyeYS.UI**:
   - DevExpress WinForms (.NET 10) arayüz bileşenlerini içerir.
   - Kesinlikle doğrudan `DbContext`'e erişemez. Yalnızca Business katmanındaki servisleri ve Core'daki sözleşmeleri kullanır.

---

## 2. Kesin Yasaklar ve "UI'da İş Mantığı Yazma" Kuralı

> [!CAUTION]
> **UI Katmanında İş Mantığı (Business Logic) Yazılması Kesinlikle Yasaktır!**
> - Form buton kliklerinde, tablo event'lerinde SQL sorgusu, doğrudan entity hesaplamaları, karmaşık validasyonlar ve `DbContext` çağrıları yapılamaz.
> - Formlar sadece kullanıcı etkileşimini alır, Business servislerini çağırır ve gelen sonucu/hata mesajını DevExpress arayüzünde gösterir.
> - Veri manipülasyonu, yetki kontrolleri, bakiye/stok hesaplamaları Business katmanında yer almalıdır.

---

## 3. Kodlama ve İsimlendirme Standartları

- **Kod Tanımlayıcıları (Identifiers)**: Tamamen **İngilizce** olmalıdır (Sınıf, Metot, Değişken, Arayüz, Tablo, Sütun isimleri: `Project`, `DailyReport`, `MaterialService`, `GetActiveProjectsAsync`).
- **Arayüz ve Hata Mesajları**: Tamamen **Türkçe** olmalıdır ("Şantiye kaydı başarıyla oluşturuldu", "Yetersiz stok miktarı: {0}").
- **Para ve Hassas Sayısal Alanlar**: Kesinlikle `decimal(18,2)` tipinde modellenmelidir. `double` veya `float` kullanılmaz.
- **Tarih Alanları**: `DateTime` (tercihen UTC veya standartlaştırılmış Türkiye yerel saati) kullanılmalı ve `CreatedAt`, `UpdatedAt` standart BaseEntity üzerinden yönetilmelidir.
- **Yumuşak Silme (Soft Delete)**: `IsDeleted` bayrağı ile yapılır. Fiziksel silme yerine soft delete uygulanır ve Global Query Filter ile filtrelenir.
- **XML Yorumları**: Public sınıf, interface ve metotlara kısa ve öz **Türkçe XML summary** yazılmalıdır. Kod içerisine gereksiz/aşırı yorum satırı eklenmemelidir.

---

## 4. Güvenlik ve Gizlilik Kuralları

- **Bağlantı Dizeleri ve API Anahtarları**: Hiçbir koşulda koda veya repoya gömülemez.
- `appsettings.Development.json` ve `.env` dosyaları `.gitignore` içerisindedir ve asla commit edilemez.
- Repoda yalnızca `appsettings.example.json` şablonu bulunmalıdır.
- Seed kullanıcılarının parolaları kesinlikle düz metin (plain text) saklanamaz. Güçlü `PBKDF2` (veya BCrypt) algoritması ile hash'lenerek saklanır.
- **Git Push Yasağı**: Otomatik ajanlar `git push` yapamaz. Yalnızca yerel commit atılır.

---

## 5. Commit Mesajı Formatı (Konvansiyonel & Türkçe)

Commit mesajları standart Conventional Commits formatında ve **Türkçe** açıklamalı olmalıdır:

- `feat: <yeni özellik açıklaması>`
- `fix: <hata düzeltmesi>`
- `refactor: <kod yeniden yapılandırması>`
- `chore: <bağımlılık, yapılandırma veya altyapı işi>`
- `docs: <dokümantasyon güncellemeleri>`
- `style: <kod biçimlendirme ve stil düzenlemeleri>`

*Örnek*: `feat: SantiyeYS.Core katmanında temel domain entityleri ve repository arayüzleri eklendi`

---

## 6. Proje ve Çözüm Klasör Yapısı

```
SantiyeYS/
├── src/
│   ├── SantiyeYS.Core/          (Domain modelleri, Enum'lar, Arayüzler)
│   ├── SantiyeYS.Data/          (EF Core DbContext, Configurations, Migrations, Seed)
│   ├── SantiyeYS.Business/      (Servisler, DTO'lar, Validation, Exceptions)
│   ├── SantiyeYS.AI/            (LLM & Analiz Servisleri)
│   └── SantiyeYS.UI/            (DevExpress WinForms Uygulaması)
├── appsettings.example.json     (Yapılandırma şablonu)
├── AGENTS.md                    (Bu belge)
├── README.md                    (Proje tanıtım ve çalıştırma rehberi)
└── SantiyeYS.sln                (.NET 10 Çözüm Dosyası)
```
