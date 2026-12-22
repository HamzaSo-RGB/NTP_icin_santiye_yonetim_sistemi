using Microsoft.EntityFrameworkCore;
using SantiyeYS.Core.Entities;
using SantiyeYS.Core.Enums;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Security;

namespace SantiyeYS.Data.Seed;

/// <summary>
/// Veritabanı başlangıç gerçekçi demo verilerini yükleyen tohumlama (Seed) sınıfı.
/// </summary>
public static class DataSeeder
{
    public const string DefaultDemoPassword = "Admin123!";

    public static async Task SeedAsync(AppDbContext context)
    {
        // 1. Rolleri ekle (idempotent)
        var roleDefinitions = new (string Name, string Description)[]
        {
            ("Admin", "Sistem Yöneticisi - Tüm modüllere tam erişim"),
            ("ProjeMuduru", "Proje Müdürü - Proje yönetimi, finans, taşeron ve raporlama"),
            ("SantiyeSefi", "Şantiye Şefi - Saha operasyonları, görevler, puantaj ve günlük raporlar"),
            ("Depocu", "Depocu - Malzeme kataloğu, depo stok hareketleri ve satın alma"),
            ("IsgUzmani", "İSG Uzmanı - İSG olayları, eğitimler, KKD zimmet ve kalite denetimi")
        };

        var existingRoles = await context.Roles.ToListAsync();
        foreach (var (name, desc) in roleDefinitions)
        {
            if (!existingRoles.Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                await context.Roles.AddAsync(new Role { Name = name, Description = desc });
            }
        }
        await context.SaveChangesAsync();

        // 2. Kullanıcıları ekle (idempotent, her kullanıcı için ayrı PBKDF2 salt)
        var allRoles = (await context.Roles.ToListAsync())
            .ToDictionary(r => r.Name, r => r.Id, StringComparer.OrdinalIgnoreCase);
        var seedUsers = new (string Username, string FullName, string Email, string RoleName, string Password)[]
        {
            ("admin", "Ahmet Yılmaz", "ahmet.yilmaz@santiyeys.local", "Admin", DefaultDemoPassword),
            ("mudur_elif", "Elif Karahan", "elif.karahan@santiyeys.local", "ProjeMuduru", DefaultDemoPassword),
            ("sefi_mehmet", "Mehmet Demir", "mehmet.demir@santiyeys.local", "SantiyeSefi", DefaultDemoPassword),
            ("depo_can", "Can Öztürk", "can.ozturk@santiyeys.local", "Depocu", DefaultDemoPassword),
            ("isg_zeynep", "Zeynep Çelik", "zeynep.celik@santiyeys.local", "IsgUzmani", DefaultDemoPassword)
        };

        var existingUsernames = new HashSet<string>(
            await context.Users.Select(u => u.Username).ToListAsync(),
            StringComparer.OrdinalIgnoreCase);
        foreach (var item in seedUsers)
        {
            if (!existingUsernames.Contains(item.Username) && allRoles.TryGetValue(item.RoleName, out int roleId))
            {
                var (hash, salt) = PasswordHasher.HashPassword(item.Password);
                await context.Users.AddAsync(new User
                {
                    Username = item.Username,
                    FullName = item.FullName,
                    Email = item.Email,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = roleId,
                    IsActive = true
                });
            }
        }
        await context.SaveChangesAsync();

        // 3. Şantiyeleri (Projeleri) ekle
        if (!await context.Projects.AnyAsync())
        {
            var projects = new List<Project>
            {
                new()
                {
                    Name = "Kuzey Marmara Konutları Projesi",
                    ProjectCode = "SNT-IST-01",
                    Address = "Kayabaşı Mah. 15. Cad. No:42 Başakşehir",
                    City = "İstanbul",
                    StartDate = new DateTime(2026, 1, 15),
                    EndDate = new DateTime(2027, 8, 30),
                    Budget = 150_000_000.00m,
                    Status = ProjectStatus.DevamEdiyor,
                    Description = "4 bloklu toplam 320 daireli konut ve sosyal tesis inşaatı."
                },
                new()
                {
                    Name = "Ege Vizyon Ticaret Merkezi",
                    ProjectCode = "SNT-IZM-02",
                    Address = "Sanayi Cad. No:110 Bornova",
                    City = "İzmir",
                    StartDate = new DateTime(2026, 3, 1),
                    EndDate = new DateTime(2027, 12, 15),
                    Budget = 280_000_000.00m,
                    Status = ProjectStatus.DevamEdiyor,
                    Description = "18 katlı ticari ofis kulesi ve yeraltı otopark projesi."
                }
            };

            await context.Projects.AddRangeAsync(projects);
            await context.SaveChangesAsync();
        }

        // 4. Personelleri (20 personel) ekle
        if (!await context.Employees.AnyAsync())
        {
            var employees = new List<Employee>
            {
                new() { FirstName = "Ali", LastName = "Korkmaz", IdentityNumber = "10293847561", PhoneNumber = "05321112233", Title = "Şantiye Şefi", DailyWage = 3500.00m, Team = "Yönetim", HireDate = new DateTime(2026, 1, 15) },
                new() { FirstName = "Hasan", LastName = "Yıldız", IdentityNumber = "21384756102", PhoneNumber = "05332223344", Title = "Kalıp Formeni", DailyWage = 2200.00m, Team = "Kalıp Ekibi", HireDate = new DateTime(2026, 1, 20) },
                new() { FirstName = "Hüseyin", LastName = "Şahin", IdentityNumber = "32475610293", PhoneNumber = "05343334455", Title = "Demir Formeni", DailyWage = 2200.00m, Team = "Demir Ekibi", HireDate = new DateTime(2026, 1, 20) },
                new() { FirstName = "Murat", LastName = "Aydın", IdentityNumber = "43561029384", PhoneNumber = "05354445566", Title = "Harita Teknikeri", DailyWage = 2500.00m, Team = "Teknik Ofis", HireDate = new DateTime(2026, 2, 1) },
                new() { FirstName = "Kemal", LastName = "Arslan", IdentityNumber = "54610293847", PhoneNumber = "05365556677", Title = "Kule Vinç Operatörü", DailyWage = 2800.00m, Team = "Makine Parkı", HireDate = new DateTime(2026, 2, 5) },
                new() { FirstName = "Emre", LastName = "Çetin", IdentityNumber = "65702938415", PhoneNumber = "05376667788", Title = "Kalıp Ustası", DailyWage = 1800.00m, Team = "Kalıp Ekibi", HireDate = new DateTime(2026, 2, 10) },
                new() { FirstName = "Osman", LastName = "Koç", IdentityNumber = "76813948526", PhoneNumber = "05387778899", Title = "Kalıp Ustası", DailyWage = 1800.00m, Team = "Kalıp Ekibi", HireDate = new DateTime(2026, 2, 10) },
                new() { FirstName = "Burak", LastName = "Özdemir", IdentityNumber = "87924059637", PhoneNumber = "05398889900", Title = "Demir Ustası", DailyWage = 1800.00m, Team = "Demir Ekibi", HireDate = new DateTime(2026, 2, 12) },
                new() { FirstName = "Salih", LastName = "Güler", IdentityNumber = "98035160748", PhoneNumber = "05411110022", Title = "Demir Ustası", DailyWage = 1800.00m, Team = "Demir Ekibi", HireDate = new DateTime(2026, 2, 12) },
                new() { FirstName = "İsmail", LastName = "Doğan", IdentityNumber = "19146271859", PhoneNumber = "05422221133", Title = "Betoncu Ustası", DailyWage = 1750.00m, Team = "Beton Ekibi", HireDate = new DateTime(2026, 2, 15) },
                new() { FirstName = "Ramazan", LastName = "Kurt", IdentityNumber = "20257382960", PhoneNumber = "05433332244", Title = "Betoncu Ustası", DailyWage = 1750.00m, Team = "Beton Ekibi", HireDate = new DateTime(2026, 2, 15) },
                new() { FirstName = "Yusuf", LastName = "Güneş", IdentityNumber = "31368493071", PhoneNumber = "05444443355", Title = "Elektrik Formeni", DailyWage = 2300.00m, Team = "Elektrik Ekibi", HireDate = new DateTime(2026, 2, 20) },
                new() { FirstName = "Serkan", LastName = "Yavuz", IdentityNumber = "42479504182", PhoneNumber = "05455554466", Title = "Mekanik Tesisat Ustası", DailyWage = 2100.00m, Team = "Mekanik Ekibi", HireDate = new DateTime(2026, 2, 20) },
                new() { FirstName = "Fatih", LastName = "Polat", IdentityNumber = "53580615293", PhoneNumber = "05466665577", Title = "Ekskavatör Operatörü", DailyWage = 2600.00m, Team = "Makine Parkı", HireDate = new DateTime(2026, 2, 22) },
                new() { FirstName = "Halil", LastName = "Kılıç", IdentityNumber = "64691726304", PhoneNumber = "05477776688", Title = "Depo Görevlisi", DailyWage = 1500.00m, Team = "Lojistik", HireDate = new DateTime(2026, 2, 25) },
                new() { FirstName = "Bülent", LastName = "Bulut", IdentityNumber = "75702837415", PhoneNumber = "05488887799", Title = "Sıva & Boya Ustası", DailyWage = 1700.00m, Team = "İnce İşler", HireDate = new DateTime(2026, 3, 1) },
                new() { FirstName = "Metin", LastName = "Aksoy", IdentityNumber = "86813948526", PhoneNumber = "05499998800", Title = "İskele Kurulum Ustası", DailyWage = 1900.00m, Team = "İskele Ekibi", HireDate = new DateTime(2026, 3, 5) },
                new() { FirstName = "Erkan", LastName = "Taş", IdentityNumber = "97924059637", PhoneNumber = "05511112244", Title = "Kaynak Ustası", DailyWage = 2000.00m, Team = "Çelik Montaj", HireDate = new DateTime(2026, 3, 8) },
                new() { FirstName = "Cem", LastName = "Yıldırım", IdentityNumber = "18035160748", PhoneNumber = "05522223355", Title = "İnşaat Mühendisi", DailyWage = 3200.00m, Team = "Saha Mühendisliği", HireDate = new DateTime(2026, 3, 10) },
                new() { FirstName = "Sinan", LastName = "Kaya", IdentityNumber = "29146271859", PhoneNumber = "05533334466", Title = "İSG Saha Elemanı", DailyWage = 1800.00m, Team = "İSG", HireDate = new DateTime(2026, 3, 12) }
            };

            await context.Employees.AddRangeAsync(employees);
            await context.SaveChangesAsync();
        }

        // 5. Malzemeleri (30 malzeme) ekle
        if (!await context.Materials.AnyAsync())
        {
            var materials = new List<Material>
            {
                // Kaba Yapı
                new() { Code = "MLZ-KBA-01", Name = "C30/37 Hazır Beton", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Metrekup, MinimumStockLevel = 50, UnitPrice = 2450.00m, Description = "Santral teslimi hazır beton" },
                new() { Code = "MLZ-KBA-02", Name = "C35/45 Hazır Beton", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Metrekup, MinimumStockLevel = 50, UnitPrice = 2650.00m, Description = "Yüksek dayanımlı perde ve kolon betonu" },
                new() { Code = "MLZ-KBA-03", Name = "Portland Çimento CEM I 42.5R", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Torba, MinimumStockLevel = 100, UnitPrice = 185.00m, Description = "50 kg kraft torba" },
                new() { Code = "MLZ-KBA-04", Name = "13.5'luk Yatay Delikli Tuğla", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Adet, MinimumStockLevel = 2000, UnitPrice = 8.50m, Description = "İç duvar örme tuğlası" },
                new() { Code = "MLZ-KBA-05", Name = "Gazbeton Blok 15 cm", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Metrekup, MinimumStockLevel = 20, UnitPrice = 1850.00m, Description = "Hafif bölme duvar bloğu" },
                new() { Code = "MLZ-KBA-06", Name = "Bims Blok 19x39x18.5 cm", Category = MaterialCategory.KabaYapi, Unit = MaterialUnit.Adet, MinimumStockLevel = 1500, UnitPrice = 14.00m, Description = "Ses ve ısı yalıtımlı bims blok" },

                // Demir Çelik
                new() { Code = "MLZ-DMR-01", Name = "Nervürlü Donatı Demiri Q8", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 10, UnitPrice = 24500.00m, Description = "B420C etriye ve pilye demiri" },
                new() { Code = "MLZ-DMR-02", Name = "Nervürlü Donatı Demiri Q10", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 15, UnitPrice = 24500.00m, Description = "B420C döşeme donatısı" },
                new() { Code = "MLZ-DMR-03", Name = "Nervürlü Donatı Demiri Q12", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 20, UnitPrice = 24200.00m, Description = "B420C boyuna donatı" },
                new() { Code = "MLZ-DMR-04", Name = "Nervürlü Donatı Demiri Q14", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 25, UnitPrice = 24200.00m, Description = "B420C kiriş ve kolon donatısı" },
                new() { Code = "MLZ-DMR-05", Name = "Nervürlü Donatı Demiri Q16", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 25, UnitPrice = 24000.00m, Description = "B420C temel ve perde donatısı" },
                new() { Code = "MLZ-DMR-06", Name = "Nervürlü Donatı Demiri Q20", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Ton, MinimumStockLevel = 20, UnitPrice = 24000.00m, Description = "B420C radye temel ağır donatı" },
                new() { Code = "MLZ-DMR-07", Name = "Çelik Hasır Q188 (150x150/6.0-6.0)", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Adet, MinimumStockLevel = 100, UnitPrice = 850.00m, Description = "5.00x2.15 ebatlarında hasır" },
                new() { Code = "MLZ-DMR-08", Name = "Kutu Profil 40x60x2 mm", Category = MaterialCategory.DemirCelik, Unit = MaterialUnit.Metre, MinimumStockLevel = 120, UnitPrice = 115.00m, Description = "6 metre çelik profil boy" },

                // İnce Yapı
                new() { Code = "MLZ-INC-01", Name = "Perlitli Sıva Alçısı 35 kg", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Torba, MinimumStockLevel = 100, UnitPrice = 145.00m, Description = "İç mekan kaba sıva alçısı" },
                new() { Code = "MLZ-INC-02", Name = "Saten Perdah Alçısı 25 kg", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Torba, MinimumStockLevel = 80, UnitPrice = 130.00m, Description = "Son kat pürüzsüz yüzey alçısı" },
                new() { Code = "MLZ-INC-03", Name = "Standart Alçıpan Levha 12.5 mm", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Metrekare, MinimumStockLevel = 200, UnitPrice = 95.00m, Description = "120x250 cm beyaz plaka" },
                new() { Code = "MLZ-INC-04", Name = "Seramik Yapıştırma Harcı C2TE 25 kg", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Torba, MinimumStockLevel = 150, UnitPrice = 190.00m, Description = "Esnek porselen yapıştırıcı" },
                new() { Code = "MLZ-INC-05", Name = "Granit Seramik 60x120 cm", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Metrekare, MinimumStockLevel = 300, UnitPrice = 420.00m, Description = "Zemin kaplama parlak granit" },
                new() { Code = "MLZ-INC-06", Name = "Silikonlu Mat İç Cephe Boyası 15 L", Category = MaterialCategory.InceYapi, Unit = MaterialUnit.Adet, MinimumStockLevel = 30, UnitPrice = 1850.00m, Description = "Silinebilir su bazlı boya" },

                // Yalıtım
                new() { Code = "MLZ-YLT-01", Name = "Bitümlü Su Yalıtım Membranı -3mm", Category = MaterialCategory.Yalitim, Unit = MaterialUnit.Metrekare, MinimumStockLevel = 250, UnitPrice = 110.00m, Description = "Polyester keçe taşıyıcılı membran" },
                new() { Code = "MLZ-YLT-02", Name = "Taşyünü Mantolama Levhası 150kg/m3 5cm", Category = MaterialCategory.Yalitim, Unit = MaterialUnit.Metrekare, MinimumStockLevel = 200, UnitPrice = 280.00m, Description = "Dış cephe yangın yalıtımlı taşyünü" },
                new() { Code = "MLZ-YLT-03", Name = "Karbonlu EPS Levha 16DNS 5cm", Category = MaterialCategory.Yalitim, Unit = MaterialUnit.Metrekare, MinimumStockLevel = 300, UnitPrice = 125.00m, Description = "Grafitli ısı yalıtım straforu" },
                new() { Code = "MLZ-YLT-04", Name = "Çift Komponentli Elastomerik Su Yalıtımı", Category = MaterialCategory.Yalitim, Unit = MaterialUnit.Torba, MinimumStockLevel = 40, UnitPrice = 850.00m, Description = "Temel ve ıslak hacim seti" },

                // Elektrik & Mekanik
                new() { Code = "MLZ-ELK-01", Name = "NHXMH Halojen Free Kablo 3x2.5 mm2", Category = MaterialCategory.Elektrik, Unit = MaterialUnit.Metre, MinimumStockLevel = 500, UnitPrice = 32.00m, Description = "Alev iletmeyen priz kablosu" },
                new() { Code = "MLZ-ELK-02", Name = "Otomatik Sigorta 1P C16A", Category = MaterialCategory.Elektrik, Unit = MaterialUnit.Adet, MinimumStockLevel = 100, UnitPrice = 165.00m, Description = "10kA yüksek kesme kapasiteli" },
                new() { Code = "MLZ-MEK-01", Name = "PPRC Kompozit Boru PN20 25 mm", Category = MaterialCategory.MekanikTesisat, Unit = MaterialUnit.Metre, MinimumStockLevel = 200, UnitPrice = 45.00m, Description = "Sıcak ve soğuk su borusu 4m boy" },
                new() { Code = "MLZ-MEK-02", Name = "PVC Sessiz Atık Su Borusu Q110", Category = MaterialCategory.MekanikTesisat, Unit = MaterialUnit.Metre, MinimumStockLevel = 150, UnitPrice = 120.00m, Description = "Kanalizasyon kolon borusu" },

                // Kimyasallar & Diğer
                new() { Code = "MLZ-KMY-01", Name = "Kalıp Ayırıcı Yağ 200 L", Category = MaterialCategory.Kimyasal, Unit = MaterialUnit.Litre, MinimumStockLevel = 200, UnitPrice = 48.00m, Description = "Ahşap ve çelik kalıp koruyucu yağ" },
                new() { Code = "MLZ-DGR-01", Name = "Teleskopik Dikme Direk 3.5m", Category = MaterialCategory.Diger, Unit = MaterialUnit.Adet, MinimumStockLevel = 500, UnitPrice = 480.00m, Description = "Döşeme altı ayarlı demir dikme" }
            };

            await context.Materials.AddRangeAsync(materials);
            await context.SaveChangesAsync();
        }

        // 6. Depoları ekle
        if (!await context.Warehouses.AnyAsync())
        {
            var project1 = await context.Projects.FirstAsync(p => p.ProjectCode == "SNT-IST-01");
            var project2 = await context.Projects.FirstAsync(p => p.ProjectCode == "SNT-IZM-02");
            var manager = await context.Employees.FirstAsync();
            var warehouses = new List<Warehouse>
            {
                new()
                {
                    Code = "DEP-IST-01",
                    Name = "Kuzey Marmara Şantiye Ana Deposu",
                    ProjectId = project1.Id,
                    Location = "A Blok Yanı Lojistik Sahası",
                    ManagerEmployeeId = manager.Id
                },
                new()
                {
                    Code = "DEP-IZM-02",
                    Name = "Ege Vizyon Şantiye Malzeme Sahası",
                    ProjectId = project2.Id,
                    Location = "Şantiye Giriş Parseli No:2",
                    ManagerEmployeeId = manager.Id
                }
            };

            await context.Warehouses.AddRangeAsync(warehouses);
            await context.SaveChangesAsync();
        }

        // 7. Örnek stok hareketlerini bağımsız ve idempotent ekle
        if (!await context.StockMovements.AnyAsync())
        {
            var project1 = await context.Projects.FirstAsync(p => p.ProjectCode == "SNT-IST-01");
            var project2 = await context.Projects.FirstAsync(p => p.ProjectCode == "SNT-IZM-02");
            var warehouse1 = await context.Warehouses.FirstAsync(w => w.Code == "DEP-IST-01");
            var warehouse2 = await context.Warehouses.FirstAsync(w => w.Code == "DEP-IZM-02");
            var mat1 = await context.Materials.FirstAsync(m => m.Code == "MLZ-KBA-01");
            var matDemir = await context.Materials.FirstAsync(m => m.Code == "MLZ-DMR-04");
            var matCimento = await context.Materials.FirstAsync(m => m.Code == "MLZ-KBA-03");

            var stockMovements = new List<StockMovement>
            {
                new()
                {
                    MovementType = StockMovementType.Giris,
                    ProjectId = project1.Id,
                    WarehouseId = warehouse1.Id,
                    MaterialId = mat1.Id,
                    Quantity = 120,
                    UnitPrice = mat1.UnitPrice,
                    TotalAmount = 120 * mat1.UnitPrice,
                    MovementDate = DateTime.UtcNow.AddDays(-10),
                    DocumentNumber = "IRS-2026-0891",
                    Description = "Temel 1. etap hazır beton sevkiyatı"
                },
                new()
                {
                    MovementType = StockMovementType.Giris,
                    ProjectId = project1.Id,
                    WarehouseId = warehouse1.Id,
                    MaterialId = matDemir.Id,
                    Quantity = 35,
                    UnitPrice = matDemir.UnitPrice,
                    TotalAmount = 35 * matDemir.UnitPrice,
                    MovementDate = DateTime.UtcNow.AddDays(-8),
                    DocumentNumber = "IRS-2026-0902",
                    Description = "İçdaş fabrikadan Q14 nervürlü demir girişi"
                },
                new()
                {
                    MovementType = StockMovementType.Cikis,
                    ProjectId = project1.Id,
                    WarehouseId = warehouse1.Id,
                    MaterialId = matDemir.Id,
                    Quantity = 12,
                    UnitPrice = matDemir.UnitPrice,
                    TotalAmount = 12 * matDemir.UnitPrice,
                    MovementDate = DateTime.UtcNow.AddDays(-3),
                    DocumentNumber = "CSH-2026-0041",
                    Description = "Radye temel montajına donatı çıkışı yapıldı"
                },
                new()
                {
                    MovementType = StockMovementType.Giris,
                    ProjectId = project2.Id,
                    WarehouseId = warehouse2.Id,
                    MaterialId = matCimento.Id,
                    Quantity = 200,
                    UnitPrice = matCimento.UnitPrice,
                    TotalAmount = 200 * matCimento.UnitPrice,
                    MovementDate = DateTime.UtcNow.AddDays(-5),
                    DocumentNumber = "IRS-2026-1144",
                    Description = "Çimsa şantiye teslimi çimento girişi"
                }
            };

            await context.StockMovements.AddRangeAsync(stockMovements);
            await context.SaveChangesAsync();
        }

        // 8. Örnek Görevleri (WBS Hiyerarşik) Ekle
        if (!await context.ProjectTasks.AnyAsync())
        {
            var project = await context.Projects.FirstAsync(p => p.ProjectCode == "SNT-IST-01");
            var employee = await context.Employees.FirstAsync();

            var parentTask = new ProjectTask
            {
                ProjectId = project.Id,
                Title = "Kaba Yapı İmalatları (A Blok)",
                Description = "Temel kazısından çatı döşemesine kadar kaba inşaat süreci",
                StartDate = new DateTime(2026, 2, 1),
                EndDate = new DateTime(2026, 7, 30),
                ProgressPercentage = 35,
                Status = ProjectTaskStatus.DevamEdiyor,
                AssignedEmployeeId = employee.Id
            };

            await context.ProjectTasks.AddAsync(parentTask);
            await context.SaveChangesAsync();

            var subTask1 = new ProjectTask
            {
                ProjectId = project.Id,
                Title = "Hafriyat ve İksa İşleri",
                Description = "Fore kazık imalatı ve genel temel kazısı",
                StartDate = new DateTime(2026, 2, 1),
                EndDate = new DateTime(2026, 2, 28),
                ProgressPercentage = 100,
                Status = ProjectTaskStatus.Tamamlandi,
                ParentId = parentTask.Id,
                AssignedEmployeeId = employee.Id
            };

            await context.ProjectTasks.AddAsync(subTask1);
            await context.SaveChangesAsync();

            var subTask2 = new ProjectTask
            {
                ProjectId = project.Id,
                Title = "Radye Temel Donatı ve Beton Dökümü",
                Description = "120 cm radye jeneral temel imalatı",
                StartDate = new DateTime(2026, 3, 1),
                EndDate = new DateTime(2026, 3, 20),
                ProgressPercentage = 80,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = parentTask.Id,
                PredecessorId = subTask1.Id,
                AssignedEmployeeId = employee.Id
            };
            await context.ProjectTasks.AddAsync(subTask2);
            await context.SaveChangesAsync();

            var subTask3 = new ProjectTask
            {
                ProjectId = project.Id,
                Title = "Bodrum Kat Kolon ve Perde İmalatları",
                Description = "Bodrum kat kalıp ve donatı işleri",
                StartDate = new DateTime(2026, 3, 21),
                EndDate = new DateTime(2026, 4, 15),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = parentTask.Id,
                PredecessorId = subTask2.Id,
                AssignedEmployeeId = employee.Id
            };

            await context.ProjectTasks.AddAsync(subTask3);
            await context.SaveChangesAsync();
        }

        // İkinci şantiye (SNT-IZM-02) için 3 seviyeli, 18 adet gerçekçi inşaat görevi ekle
        var project2Entity = await context.Projects.FirstOrDefaultAsync(p => p.ProjectCode == "SNT-IZM-02");
        if (project2Entity != null && !await context.ProjectTasks.AnyAsync(t => t.ProjectId == project2Entity.Id))
        {
            var employees = await context.Employees.Take(5).ToListAsync();
            int? emp1 = employees.ElementAtOrDefault(0)?.Id;
            int? emp2 = employees.ElementAtOrDefault(1)?.Id;
            int? emp3 = employees.ElementAtOrDefault(2)?.Id;
            int? emp4 = employees.ElementAtOrDefault(3)?.Id;

            // Seviye 1: Ana Fazlar
            var fazKaba = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "1. Kaba İnşaat Fazı",
                Description = "Hafriyat, temel ve taşıyıcı sistem imalatları",
                StartDate = new DateTime(2026, 9, 1),
                EndDate = new DateTime(2026, 12, 25),
                ProgressPercentage = 76,
                Status = ProjectTaskStatus.DevamEdiyor,
                AssignedEmployeeId = emp1
            };
            var fazCati = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "2. Çatı ve Cephe İşleri",
                Description = "Çelik çatı, su yalıtımı ve dış cephe kaplama",
                StartDate = new DateTime(2026, 12, 26),
                EndDate = new DateTime(2027, 2, 15),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                AssignedEmployeeId = emp2
            };
            var fazInce = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "3. Tesisat ve İnce İşler",
                Description = "Elektrik, mekanik tesisat, sıva, seramik ve boya",
                StartDate = new DateTime(2027, 1, 10),
                EndDate = new DateTime(2027, 4, 30),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                AssignedEmployeeId = emp3
            };

            await context.ProjectTasks.AddRangeAsync(fazKaba, fazCati, fazInce);
            await context.SaveChangesAsync();

            // Seviye 2: Alt Gruplar
            var grpHafriyat = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "1.1 Hafriyat ve Zemin İyileştirme",
                StartDate = new DateTime(2026, 9, 1),
                EndDate = new DateTime(2026, 10, 10),
                ProgressPercentage = 100,
                Status = ProjectTaskStatus.Tamamlandi,
                ParentId = fazKaba.Id,
                AssignedEmployeeId = emp2
            };
            var grpTemel = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "1.2 Temel İşleri",
                StartDate = new DateTime(2026, 10, 11),
                EndDate = new DateTime(2026, 11, 20),
                ProgressPercentage = 93,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = fazKaba.Id,
                AssignedEmployeeId = emp3
            };
            var grpKat = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "1.3 Kat İmalatları (Kolon-Kiriş)",
                StartDate = new DateTime(2026, 11, 15),
                EndDate = new DateTime(2026, 12, 25),
                ProgressPercentage = 49,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = fazKaba.Id,
                AssignedEmployeeId = emp1
            };
            var grpTesisat = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "3.1 Elektrik ve Mekanik Tesisat",
                StartDate = new DateTime(2027, 1, 10),
                EndDate = new DateTime(2027, 2, 28),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = fazInce.Id,
                AssignedEmployeeId = emp4
            };
            var grpBoya = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "3.2 Sıva, Seramik ve Boya İşleri",
                StartDate = new DateTime(2027, 3, 1),
                EndDate = new DateTime(2027, 4, 30),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = fazInce.Id,
                AssignedEmployeeId = emp3
            };

            await context.ProjectTasks.AddRangeAsync(grpHafriyat, grpTemel, grpKat, grpTesisat, grpBoya);
            await context.SaveChangesAsync();

            // Seviye 3: Yaprak Görevler (Bağımlılıklar + En az 2 Gecikmiş Görev)
            var tKazı = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Kazı ve İksa İşleri",
                StartDate = new DateTime(2026, 9, 1),
                EndDate = new DateTime(2026, 9, 25),
                ProgressPercentage = 100,
                Status = ProjectTaskStatus.Tamamlandi,
                ParentId = grpHafriyat.Id,
                AssignedEmployeeId = emp2
            };
            await context.ProjectTasks.AddAsync(tKazı);
            await context.SaveChangesAsync();

            var tGrobeton = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Grobeton ve Temel Yalıtımı",
                StartDate = new DateTime(2026, 9, 26),
                EndDate = new DateTime(2026, 10, 10),
                ProgressPercentage = 100,
                Status = ProjectTaskStatus.Tamamlandi,
                ParentId = grpHafriyat.Id,
                PredecessorId = tKazı.Id,
                AssignedEmployeeId = emp2
            };
            await context.ProjectTasks.AddAsync(tGrobeton);
            await context.SaveChangesAsync();

            var tTemelDonati = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Radye Temel Donatı Montajı",
                StartDate = new DateTime(2026, 10, 11),
                EndDate = new DateTime(2026, 10, 31),
                ProgressPercentage = 100,
                Status = ProjectTaskStatus.Tamamlandi,
                ParentId = grpTemel.Id,
                PredecessorId = tGrobeton.Id,
                AssignedEmployeeId = emp3
            };
            await context.ProjectTasks.AddAsync(tTemelDonati);
            await context.SaveChangesAsync();

            // Gecikmiş Görev 1: Bitiş 2026-11-20, İlerleme %85
            var tTemelBeton = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Radye Temel Beton Dökümü",
                Description = "Hava muhalefeti nedeniyle kısmi gecikme",
                StartDate = new DateTime(2026, 11, 1),
                EndDate = new DateTime(2026, 11, 20),
                ProgressPercentage = 85,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = grpTemel.Id,
                PredecessorId = tTemelDonati.Id,
                AssignedEmployeeId = emp3
            };

            // Gecikmiş Görev 2: Bitiş 2026-11-30, İlerleme %60
            var tZeminKolon = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Zemin Kat Kolon ve Kiriş İmalatı",
                StartDate = new DateTime(2026, 11, 15),
                EndDate = new DateTime(2026, 11, 30),
                ProgressPercentage = 60,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = grpKat.Id,
                AssignedEmployeeId = emp1
            };

            var tBirinciKat = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "1. Kat Döşeme Kalıp ve Beton",
                StartDate = new DateTime(2026, 12, 1),
                EndDate = new DateTime(2026, 12, 25),
                ProgressPercentage = 40,
                Status = ProjectTaskStatus.DevamEdiyor,
                ParentId = grpKat.Id,
                AssignedEmployeeId = emp1
            };

            await context.ProjectTasks.AddRangeAsync(tTemelBeton, tZeminKolon, tBirinciKat);
            await context.SaveChangesAsync();

            var tCelikCati = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Çelik Çatı Konstrüksiyon Montajı",
                StartDate = new DateTime(2026, 12, 26),
                EndDate = new DateTime(2027, 1, 20),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = fazCati.Id,
                PredecessorId = tBirinciKat.Id,
                AssignedEmployeeId = emp2
            };

            var tCatiYalitim = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Çatı Isı ve Su Yalıtımı",
                StartDate = new DateTime(2027, 1, 21),
                EndDate = new DateTime(2027, 2, 15),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = fazCati.Id,
                AssignedEmployeeId = emp2
            };

            var tElektrik = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Elektrik Kablolama ve Pano Altyapısı",
                StartDate = new DateTime(2027, 1, 10),
                EndDate = new DateTime(2027, 2, 10),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = grpTesisat.Id,
                AssignedEmployeeId = emp4
            };

            var tMekanik = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Mekanik Sıhhi ve Yangın Tesisatı",
                StartDate = new DateTime(2027, 1, 20),
                EndDate = new DateTime(2027, 2, 28),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = grpTesisat.Id,
                AssignedEmployeeId = emp4
            };

            var tSiva = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "İç Cephe Alçı Sıva İşleri",
                StartDate = new DateTime(2027, 3, 1),
                EndDate = new DateTime(2027, 3, 30),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = grpBoya.Id,
                AssignedEmployeeId = emp3
            };

            var tBoya = new ProjectTask
            {
                ProjectId = project2Entity.Id,
                Title = "Seramik ve İç Cephe Boya İşleri",
                StartDate = new DateTime(2027, 4, 1),
                EndDate = new DateTime(2027, 4, 30),
                ProgressPercentage = 0,
                Status = ProjectTaskStatus.Baslamadi,
                ParentId = grpBoya.Id,
                AssignedEmployeeId = emp3
            };

            await context.ProjectTasks.AddRangeAsync(
                tCelikCati, tCatiYalitim,
                tElektrik, tMekanik, tSiva, tBoya);
            await context.SaveChangesAsync();
        }

        // 9. Örnek Taşeronlar (3 adet, bağımsız idempotent)
        if (!await context.Subcontractors.AnyAsync())
        {
            var subs = new List<Subcontractor>
            {
                new()
                {
                    CompanyName = "Anadolu Kaba Yapı İnşaat Ltd. Şti.",
                    ContactPerson = "Mustafa Yıldız",
                    PhoneNumber = "05321110001",
                    Email = "info@anadolukaba.local",
                    TaxOffice = "Başakşehir",
                    TaxNumber = BuildSyntheticVkn(1),
                    TradeCategory = "Kaba İnşaat (Kalıp & Demir)",
                    Address = "Başakşehir, İstanbul",
                    IsActive = true
                },
                new()
                {
                    CompanyName = "Ege Volt Elektrik Mühendislik A.Ş.",
                    ContactPerson = "Selim Aydın",
                    PhoneNumber = "05332220002",
                    Email = "info@egevolt.local",
                    TaxOffice = "Bornova",
                    TaxNumber = BuildSyntheticVkn(2),
                    TradeCategory = "Elektrik Tesisatı",
                    Address = "Bornova, İzmir",
                    IsActive = true
                },
                new()
                {
                    CompanyName = "Marmara Mekanik & İklimlendirme Ltd. Şti.",
                    ContactPerson = "Hasan Çetin",
                    PhoneNumber = "05343330003",
                    Email = "info@marmaramekanik.local",
                    TaxOffice = "İkitelli",
                    TaxNumber = BuildSyntheticVkn(3),
                    TradeCategory = "Mekanik Tesisat",
                    Address = "İkitelli, İstanbul",
                    IsActive = true
                }
            };
            await context.Subcontractors.AddRangeAsync(subs);
            await context.SaveChangesAsync();
        }

        // 10. Personel Şantiye/Taşeron Dağılımı, Son Ay Puantajı ve Avanslar (P4)
        var p1 = await context.Projects.FirstOrDefaultAsync(p => p.ProjectCode == "SNT-IST-01");
        var p2 = await context.Projects.FirstOrDefaultAsync(p => p.ProjectCode == "SNT-IZM-02");
        var primarySub = await context.Subcontractors.OrderBy(s => s.Id).FirstOrDefaultAsync();

        if (p1 != null && p2 != null)
        {
            var allEmployees = await context.Employees.OrderBy(e => e.Id).ToListAsync();
            for (int i = 0; i < allEmployees.Count; i++)
            {
                var emp = allEmployees[i];
                if (!emp.ProjectId.HasValue)
                {
                    emp.ProjectId = i < 10 ? p1.Id : p2.Id;
                }
                if (primarySub != null && i >= 16 && !emp.SubcontractorId.HasValue)
                {
                    emp.SubcontractorId = primarySub.Id;
                }
                emp.IdentityNumber = BuildSyntheticTckn(i + 1);
            }
            await context.SaveChangesAsync();

            if (!await context.Attendances.AnyAsync() && allEmployees.Count > 0)
            {
                var today = DateTime.Today;
                var attList = new List<Attendance>();
                for (int dayOffset = 1; dayOffset <= 15; dayOffset++)
                {
                    var date = today.AddDays(-dayOffset);
                    for (int i = 0; i < allEmployees.Count; i++)
                    {
                        var emp = allEmployees[i];
                        if (!emp.ProjectId.HasValue) continue;

                        var status = AttendanceStatus.Geldi;
                        decimal overtime = 0m;

                        if (i == 2 && dayOffset == 3) status = AttendanceStatus.Gelmedi;
                        else if (i == 5 && dayOffset == 4) status = AttendanceStatus.Raporlu;
                        else if (i == 8 && dayOffset == 5) status = AttendanceStatus.Izinli;
                        else if (i % 4 == 0 && dayOffset % 3 == 0) overtime = 2m;

                        attList.Add(new Attendance
                        {
                            EmployeeId = emp.Id,
                            ProjectId = emp.ProjectId.Value,
                            Date = date,
                            Status = status,
                            OvertimeHours = overtime
                        });
                    }
                }
                await context.Attendances.AddRangeAsync(attList);
                await context.SaveChangesAsync();
            }

            if (!await context.Advances.AnyAsync() && allEmployees.Count >= 6)
            {
                var advances = new List<Advance>
                {
                    new() { EmployeeId = allEmployees[0].Id, Amount = 3000m, RequestDate = DateTime.Today.AddDays(-10), ApprovalDate = DateTime.Today.AddDays(-10), Status = AdvanceStatus.Onaylandi, Description = "Ailevi ihtiyaç avansı" },
                    new() { EmployeeId = allEmployees[1].Id, Amount = 2500m, RequestDate = DateTime.Today.AddDays(-8), ApprovalDate = DateTime.Today.AddDays(-8), Status = AdvanceStatus.Odendi, Description = "Yol ve yemek avansı" },
                    new() { EmployeeId = allEmployees[2].Id, Amount = 1500m, RequestDate = DateTime.Today.AddDays(-6), ApprovalDate = DateTime.Today.AddDays(-6), Status = AdvanceStatus.Onaylandi, Description = "Sağlık gideri avansı" },
                    new() { EmployeeId = allEmployees[3].Id, Amount = 4000m, RequestDate = DateTime.Today.AddDays(-5), ApprovalDate = DateTime.Today.AddDays(-5), Status = AdvanceStatus.Onaylandi, Description = "Kira avansı" },
                    new() { EmployeeId = allEmployees[4].Id, Amount = 2000m, RequestDate = DateTime.Today.AddDays(-3), ApprovalDate = DateTime.Today.AddDays(-3), Status = AdvanceStatus.Odendi, Description = "Haftalık avans" },
                    new() { EmployeeId = allEmployees[5].Id, Amount = 1800m, RequestDate = DateTime.Today.AddDays(-2), ApprovalDate = DateTime.Today.AddDays(-2), Status = AdvanceStatus.Onaylandi, Description = "Acil nakit ihtiyacı" }
                };
                await context.Advances.AddRangeAsync(advances);
                await context.SaveChangesAsync();
            }
        }

        // 11. Örnek Sözleşmeler ve İş Kalemleri (3 sözleşme, her birinde 4 kalem - P5)
        if (!await context.Contracts.AnyAsync())
        {
            var allSubs = await context.Subcontractors.OrderBy(s => s.Id).ToListAsync();

            if (p1 != null && p2 != null && allSubs.Count >= 3)
            {
                var c1 = new Contract
                {
                    ProjectId = p1.Id,
                    SubcontractorId = allSubs[0].Id,
                    ContractNumber = "SZL-2026-001",
                    Title = "A Blok Kaba İnşaat İşleri",
                    StartDate = new DateTime(2026, 2, 1),
                    EndDate = new DateTime(2026, 12, 31),
                    Status = ContractStatus.Yururlukte,
                    RetentionRate = 5m,
                    Items = new List<ContractItem>
                    {
                        new() { PozNo = "15.150.1001", Description = "Betonarme Kalıbı Yapılması", Unit = "m2", Quantity = 5000m, UnitPrice = 420m, TotalPrice = 2_100_000m },
                        new() { PozNo = "15.160.1002", Description = "Nervürlü Donatı Demiri İşçiliği", Unit = "Ton", Quantity = 450m, UnitPrice = 6500m, TotalPrice = 2_925_000m },
                        new() { PozNo = "15.140.1003", Description = "C30/37 Beton Dökümü ve Vibrasyon", Unit = "m3", Quantity = 3200m, UnitPrice = 380m, TotalPrice = 1_216_000m },
                        new() { PozNo = "15.210.1004", Description = "13.5'luk Tuğla Duvar Örülmesi", Unit = "m2", Quantity = 2500m, UnitPrice = 310m, TotalPrice = 775_000m }
                    }
                };
                c1.TotalAmount = c1.Items.Sum(i => i.TotalPrice);

                var c2 = new Contract
                {
                    ProjectId = p2.Id,
                    SubcontractorId = allSubs[1].Id,
                    ContractNumber = "SZL-2026-002",
                    Title = "Ticaret Merkezi Elektrik Tesisatı",
                    StartDate = new DateTime(2026, 4, 1),
                    EndDate = new DateTime(2027, 3, 31),
                    Status = ContractStatus.Yururlukte,
                    RetentionRate = 5m,
                    Items = new List<ContractItem>
                    {
                        new() { PozNo = "35.110.2001", Description = "NHXMH 3x2.5 Kablo Çekimi", Unit = "Metre", Quantity = 12000m, UnitPrice = 65m, TotalPrice = 780_000m },
                        new() { PozNo = "35.120.2002", Description = "Kablo Tavası Montajı", Unit = "Metre", Quantity = 1800m, UnitPrice = 240m, TotalPrice = 432_000m },
                        new() { PozNo = "35.130.2003", Description = "Ana Dağıtım Panosu Montajı", Unit = "Adet", Quantity = 24m, UnitPrice = 18500m, TotalPrice = 444_000m },
                        new() { PozNo = "35.140.2004", Description = "LED Armatür Montajı", Unit = "Adet", Quantity = 650m, UnitPrice = 450m, TotalPrice = 292_500m }
                    }
                };
                c2.TotalAmount = c2.Items.Sum(i => i.TotalPrice);

                var c3 = new Contract
                {
                    ProjectId = p1.Id,
                    SubcontractorId = allSubs[2].Id,
                    ContractNumber = "SZL-2026-003",
                    Title = "Mekanik Sıhhi ve Yangın Tesisatı",
                    StartDate = new DateTime(2026, 5, 1),
                    EndDate = new DateTime(2027, 4, 30),
                    Status = ContractStatus.Yururlukte,
                    RetentionRate = 5m,
                    Items = new List<ContractItem>
                    {
                        new() { PozNo = "25.110.3001", Description = "PPRC Temiz Su Borusu Montajı", Unit = "Metre", Quantity = 4500m, UnitPrice = 110m, TotalPrice = 495_000m },
                        new() { PozNo = "25.120.3002", Description = "PVC Atık Su Borusu Montajı", Unit = "Metre", Quantity = 2200m, UnitPrice = 165m, TotalPrice = 363_000m },
                        new() { PozNo = "25.130.3003", Description = "Yangın Sprinkler Hattı", Unit = "Metre", Quantity = 3000m, UnitPrice = 220m, TotalPrice = 660_000m },
                        new() { PozNo = "25.140.3004", Description = "Kazan Dairesi Kollektör Montajı", Unit = "Adet", Quantity = 4m, UnitPrice = 45000m, TotalPrice = 180_000m }
                    }
                };
                c3.TotalAmount = c3.Items.Sum(i => i.TotalPrice);

                await context.Contracts.AddRangeAsync(c1, c2, c3);
                await context.SaveChangesAsync();
            }
        }

        // 12. Örnek Hakedişler (Her sözleşme için Ödendi, Onaylandı, Taslak - P5)
        if (!await context.ProgressPayments.AnyAsync())
        {
            var contracts = await context.Contracts.Include(c => c.Items).OrderBy(c => c.Id).ToListAsync();
            foreach (var c in contracts)
            {
                var firstItem = c.Items.FirstOrDefault();
                if (firstItem == null) continue;

                decimal q1 = Math.Round(firstItem.Quantity * 0.20m, 2);
                decimal g1 = Math.Round(q1 * firstItem.UnitPrice, 2);
                decimal d1 = Math.Round(g1 * 0.05948m, 2);
                decimal v1 = Math.Round(g1 * 0.20m, 2);

                decimal q2 = Math.Round(firstItem.Quantity * 0.45m, 2);
                decimal dq2 = q2 - q1;
                decimal g2 = Math.Round(dq2 * firstItem.UnitPrice, 2);
                decimal d2 = Math.Round(g2 * 0.05948m, 2);
                decimal v2 = Math.Round(g2 * 0.20m, 2);

                decimal q3 = Math.Round(firstItem.Quantity * 0.60m, 2);
                decimal dq3 = q3 - q2;
                decimal g3 = Math.Round(dq3 * firstItem.UnitPrice, 2);
                decimal d3 = Math.Round(g3 * 0.05948m, 2);
                decimal v3 = Math.Round(g3 * 0.20m, 2);

                var pp1 = new ProgressPayment
                {
                    ProjectId = c.ProjectId,
                    SubcontractorId = c.SubcontractorId,
                    ContractId = c.Id,
                    PaymentNumber = 1,
                    Period = "Ekim 2026",
                    GrossAmount = g1,
                    TotalDeductions = d1,
                    VatRate = 20m,
                    VatAmount = v1,
                    NetAmount = g1 - d1 + v1,
                    Status = ProgressPaymentStatus.Odendi,
                    Items = new List<ProgressPaymentItem>
                    {
                        new() { ContractItemId = firstItem.Id, PozNo = firstItem.PozNo, Description = firstItem.Description, Unit = firstItem.Unit, PreviousCumulativeQuantity = 0m, CumulativeQuantity = q1, Quantity = q1, UnitPrice = firstItem.UnitPrice, TotalPrice = g1 }
                    }
                };

                var pp2 = new ProgressPayment
                {
                    ProjectId = c.ProjectId,
                    SubcontractorId = c.SubcontractorId,
                    ContractId = c.Id,
                    PaymentNumber = 2,
                    Period = "Kasım 2026",
                    GrossAmount = g2,
                    TotalDeductions = d2,
                    VatRate = 20m,
                    VatAmount = v2,
                    NetAmount = g2 - d2 + v2,
                    Status = ProgressPaymentStatus.Onaylandi,
                    Items = new List<ProgressPaymentItem>
                    {
                        new() { ContractItemId = firstItem.Id, PozNo = firstItem.PozNo, Description = firstItem.Description, Unit = firstItem.Unit, PreviousCumulativeQuantity = q1, CumulativeQuantity = q2, Quantity = dq2, UnitPrice = firstItem.UnitPrice, TotalPrice = g2 }
                    }
                };

                var pp3 = new ProgressPayment
                {
                    ProjectId = c.ProjectId,
                    SubcontractorId = c.SubcontractorId,
                    ContractId = c.Id,
                    PaymentNumber = 3,
                    Period = "Aralık 2026",
                    GrossAmount = g3,
                    TotalDeductions = d3,
                    VatRate = 20m,
                    VatAmount = v3,
                    NetAmount = g3 - d3 + v3,
                    Status = ProgressPaymentStatus.Taslak,
                    Items = new List<ProgressPaymentItem>
                    {
                        new() { ContractItemId = firstItem.Id, PozNo = firstItem.PozNo, Description = firstItem.Description, Unit = firstItem.Unit, PreviousCumulativeQuantity = q2, CumulativeQuantity = q3, Quantity = dq3, UnitPrice = firstItem.UnitPrice, TotalPrice = g3 }
                    }
                };

                await context.ProgressPayments.AddRangeAsync(pp1, pp2, pp3);
            }
            await context.SaveChangesAsync();
        }

        // 13. Tedarikçileri bağımsız ve idempotent ekle
        if (!await context.Suppliers.AnyAsync())
        {
            var suppliers = new List<Supplier>
            {
                new() { CompanyName = "Anadolu Yapı Market A.Ş.", ContactPerson = "Murat Aksoy", PhoneNumber = "02125551001", Email = "satis@anadoluyapi.local", TaxNumber = BuildSyntheticVkn(4), TaxOffice = "Başakşehir", Address = "İstanbul" },
                new() { CompanyName = "Ege Elektrik Tedarik Ltd. Şti.", ContactPerson = "Derya Şen", PhoneNumber = "02325551002", Email = "teklif@egeelektrik.local", TaxNumber = BuildSyntheticVkn(5), TaxOffice = "Bornova", Address = "İzmir" },
                new() { CompanyName = "Marmara Demir Çelik A.Ş.", ContactPerson = "Ömer Kılıç", PhoneNumber = "02625551003", Email = "siparis@marmarademir.local", TaxNumber = BuildSyntheticVkn(6), TaxOffice = "Gebze", Address = "Kocaeli" },
                new() { CompanyName = "Kent Mekanik Malzeme Ltd. Şti.", ContactPerson = "Esra Yalçın", PhoneNumber = "03125551004", Email = "bilgi@kentmekanik.local", TaxNumber = BuildSyntheticVkn(7), TaxOffice = "Çankaya", Address = "Ankara" }
            };
            await context.Suppliers.AddRangeAsync(suppliers);
            await context.SaveChangesAsync();
        }

        // 14. Satın alma talebi üst kayıtlarını ekle
        if (!await context.PurchaseRequests.AnyAsync())
        {
            var project1 = await context.Projects.FirstAsync(project => project.ProjectCode == "SNT-IST-01");
            var project2 = await context.Projects.FirstAsync(project => project.ProjectCode == "SNT-IZM-02");
            var requester = await context.Users.FirstAsync(user => user.Username == "sefi_mehmet");
            var requests = new List<PurchaseRequest>
            {
                new() { ProjectId = project1.Id, RequestNumber = "PR-2026-SEED-001", RequestedByUserId = requester.Id, RequestDate = DateTime.UtcNow.AddDays(-12), RequiredDate = DateTime.UtcNow.AddDays(10), Status = PurchaseRequestStatus.Onaylandi, Description = "Kaba yapı demir ihtiyacı" },
                new() { ProjectId = project1.Id, RequestNumber = "PR-2026-SEED-002", RequestedByUserId = requester.Id, RequestDate = DateTime.UtcNow.AddDays(-10), RequiredDate = DateTime.UtcNow.AddDays(14), Status = PurchaseRequestStatus.Onaylandi, Description = "Şantiye çimento stoku" },
                new() { ProjectId = project2.Id, RequestNumber = "PR-2026-SEED-003", RequestedByUserId = requester.Id, RequestDate = DateTime.UtcNow.AddDays(-8), RequiredDate = DateTime.UtcNow.AddDays(20), Status = PurchaseRequestStatus.Onaylandi, Description = "Elektrik tesisatı kablosu" },
                new() { ProjectId = project1.Id, RequestNumber = "PR-2026-SEED-004", RequestedByUserId = requester.Id, RequestDate = DateTime.UtcNow.AddDays(-3), RequiredDate = DateTime.UtcNow.AddDays(7), Status = PurchaseRequestStatus.Beklemede, Description = "Beton döküm planlaması" },
                new() { ProjectId = project2.Id, RequestNumber = "PR-2026-SEED-005", RequestedByUserId = requester.Id, RequestDate = DateTime.UtcNow.AddDays(-2), RequiredDate = DateTime.UtcNow.AddDays(9), Status = PurchaseRequestStatus.Reddedildi, Description = "Mekanik tesisat boru talebi" }
            };
            await context.PurchaseRequests.AddRangeAsync(requests);
            await context.SaveChangesAsync();
        }

        // 15. Satın alma talep kalemlerini ebeveyn kayıtlar kaydedildikten sonra ekle
        if (!await context.PurchaseRequestItems.AnyAsync())
        {
            var requests = await context.PurchaseRequests.OrderBy(request => request.RequestNumber).Take(5).ToListAsync();
            var materials = await context.Materials.ToDictionaryAsync(material => material.Code);
            if (requests.Count == 5)
            {
                var requestItems = new List<PurchaseRequestItem>
                {
                    new() { PurchaseRequestId = requests[0].Id, MaterialId = materials["MLZ-DMR-04"].Id, RequestedQuantity = 80, Unit = MaterialUnit.Ton.ToString(), Description = "Q14 donatı demiri" },
                    new() { PurchaseRequestId = requests[1].Id, MaterialId = materials["MLZ-KBA-03"].Id, RequestedQuantity = 100, Unit = MaterialUnit.Torba.ToString(), Description = "50 kg çimento torbası" },
                    new() { PurchaseRequestId = requests[2].Id, MaterialId = materials["MLZ-ELK-01"].Id, RequestedQuantity = 500, Unit = MaterialUnit.Metre.ToString(), Description = "Halojensiz tesisat kablosu" },
                    new() { PurchaseRequestId = requests[3].Id, MaterialId = materials["MLZ-KBA-01"].Id, RequestedQuantity = 50, Unit = MaterialUnit.Metrekup.ToString(), Description = "C30/37 hazır beton" },
                    new() { PurchaseRequestId = requests[4].Id, MaterialId = materials["MLZ-MEK-01"].Id, RequestedQuantity = 100, Unit = MaterialUnit.Metre.ToString(), Description = "PPRC kompozit boru" }
                };
                await context.PurchaseRequestItems.AddRangeAsync(requestItems);
                await context.SaveChangesAsync();
            }
        }

        // 16. Sipariş üst kayıtlarını talep ve tedarikçi kayıtlarından sonra ekle
        if (!await context.PurchaseOrders.AnyAsync())
        {
            var requests = await context.PurchaseRequests
                .Where(request => request.RequestNumber.StartsWith("PR-2026-SEED-00") && request.Status == PurchaseRequestStatus.Onaylandi)
                .OrderBy(request => request.RequestNumber)
                .Take(3)
                .ToListAsync();
            var suppliers = await context.Suppliers.OrderBy(supplier => supplier.Id).Take(3).ToListAsync();
            if (requests.Count == 3 && suppliers.Count == 3)
            {
                var orders = requests.Select((request, index) => new PurchaseOrder
                {
                    OrderNumber = $"PO-2026-SEED-00{index + 1}",
                    PurchaseRequestId = request.Id,
                    SupplierId = suppliers[index].Id,
                    OrderDate = DateTime.UtcNow.AddDays(-7 + index),
                    ExpectedDeliveryDate = DateTime.UtcNow.AddDays(8 + index),
                    Status = PurchaseOrderStatus.TedarikciyeGonderildi,
                    DeliveryAddress = request.ProjectId == requests[0].ProjectId ? "Aktif şantiye depo sahası" : "Ege Vizyon şantiye depo sahası"
                }).ToList();
                await context.PurchaseOrders.AddRangeAsync(orders);
                foreach (var request in requests)
                {
                    request.Status = PurchaseRequestStatus.SipariseDonustu;
                }
                await context.SaveChangesAsync();
            }
        }

        // 17. Sipariş kalemlerini sipariş üst kayıtları kaydedildikten sonra ekle
        if (!await context.PurchaseOrderItems.AnyAsync())
        {
            var orders = await context.PurchaseOrders
                .Where(order => order.OrderNumber.StartsWith("PO-2026-SEED-00"))
                .Include(order => order.PurchaseRequest)
                .OrderBy(order => order.OrderNumber)
                .ToListAsync();
            int[] orderRequestIds = orders
                .Where(order => order.PurchaseRequestId.HasValue)
                .Select(order => order.PurchaseRequestId!.Value)
                .ToArray();
            var requestItems = await context.PurchaseRequestItems
                .Where(item => orderRequestIds.Contains(item.PurchaseRequestId))
                .Include(item => item.Material)
                .ToListAsync();
            var orderItems = new List<PurchaseOrderItem>();
            foreach (var order in orders)
            {
                var requestLines = requestItems.Where(item => item.PurchaseRequestId == order.PurchaseRequestId);
                foreach (var requestLine in requestLines)
                {
                    decimal unitPrice = requestLine.Material.UnitPrice;
                    orderItems.Add(new PurchaseOrderItem
                    {
                        PurchaseOrderId = order.Id,
                        MaterialId = requestLine.MaterialId,
                        Quantity = requestLine.RequestedQuantity,
                        UnitPrice = unitPrice,
                        TotalPrice = requestLine.RequestedQuantity * unitPrice,
                        DeliveredQuantity = 0
                    });
                    order.TotalAmount += requestLine.RequestedQuantity * unitPrice;
                }
            }
            if (orderItems.Count > 0)
            {
                await context.PurchaseOrderItems.AddRangeAsync(orderItems);
                await context.SaveChangesAsync();
            }
        }

        // 18. Örnek kısmi teslimatı stok giriş hareketi olarak idempotent ekle
        const string seededDeliveryNumber = "TES-PO-2026-SEED-001";
        if (!await context.StockMovements.AnyAsync(movement => movement.DocumentNumber == seededDeliveryNumber))
        {
            var order = await context.PurchaseOrders.FirstOrDefaultAsync(item => item.OrderNumber == "PO-2026-SEED-001");
            if (order?.PurchaseRequestId is int requestId)
            {
                var request = await context.PurchaseRequests.FirstAsync(item => item.Id == requestId);
                var orderItem = await context.PurchaseOrderItems.FirstOrDefaultAsync(item => item.PurchaseOrderId == order.Id);
                var warehouse = await context.Warehouses.FirstOrDefaultAsync(item => item.ProjectId == request.ProjectId);
                if (orderItem != null && warehouse != null && orderItem.Quantity > 20)
                {
                    decimal delivered = 20;
                    orderItem.DeliveredQuantity = delivered;
                    order.Status = PurchaseOrderStatus.KismiTeslim;
                    await context.StockMovements.AddAsync(new StockMovement
                    {
                        MovementType = StockMovementType.Giris,
                        ProjectId = request.ProjectId,
                        WarehouseId = warehouse.Id,
                        MaterialId = orderItem.MaterialId,
                        Quantity = delivered,
                        UnitPrice = orderItem.UnitPrice,
                        TotalAmount = delivered * orderItem.UnitPrice,
                        MovementDate = DateTime.UtcNow.AddDays(-1),
                        DocumentNumber = seededDeliveryNumber,
                        Description = "PO-2026-SEED-001 siparişinin örnek kısmi teslimatı"
                    });
                    await context.SaveChangesAsync();
                }
            }
        }


        await SeedProjectsAndTasksAsync(context);
        await SeedSubcontractorsAndContractsAsync(context);
        await SeedProgressPaymentsAsync(context);
        await SeedEmployeesAttendanceAndAdvancesAsync(context);
        await SeedWarehousesSuppliersAndMaterialsAsync(context);
        await SeedStockMovementsAsync(context);
        await SeedProcurementAsync(context);
        await SeedDailyReportsAsync(context);
    }

    private static async Task SeedProjectsAndTasksAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var projectDefinitions = new (string Code, string Name, string Address, string City, int StartOffset, int EndOffset, decimal Budget, ProjectStatus Status, string Description)[]
        {
            ("SNT-ANK-03", "Ankara Yenişehir Eğitim Kampüsü", "Üniversiteler Mah. 1600. Cad. No:18 Çankaya", "Ankara", -210, 180, 95_000_000m, ProjectStatus.DevamEdiyor, "Eğitim ve laboratuvar binaları yapım işi."),
            ("SNT-BRS-04", "Bursa Nilüfer Sağlık Kompleksi", "Odunluk Mah. Akademi Cad. No:24 Nilüfer", "Bursa", -150, 300, 175_000_000m, ProjectStatus.Planlama, "Poliklinik ve sağlık hizmetleri kompleksi."),
            ("SNT-ANT-05", "Antalya Lara Turizm Tesisi", "Güzeloba Mah. Turizm Yolu No:7 Muratpaşa", "Antalya", -300, 30, 125_000_000m, ProjectStatus.DevamEdiyor, "Tamamlanmaya yakın konaklama tesisi; teslim işleri sürüyor.")
        };

        foreach (var item in projectDefinitions)
        {
            bool exists = await context.Projects.AnyAsync(project => project.ProjectCode == item.Code || project.Name == item.Name);
            if (exists)
            {
                continue;
            }

            await context.Projects.AddAsync(new Project
            {
                ProjectCode = item.Code,
                Name = item.Name,
                Address = item.Address,
                City = item.City,
                StartDate = today.AddDays(item.StartOffset),
                EndDate = today.AddDays(item.EndOffset),
                Budget = item.Budget,
                Status = item.Status,
                Description = item.Description
            });
            await context.SaveChangesAsync();
        }

        var projects = await context.Projects
            .Where(project => project.ProjectCode == "SNT-ANK-03" || project.ProjectCode == "SNT-BRS-04" || project.ProjectCode == "SNT-ANT-05")
            .ToListAsync();

        foreach (var project in projects)
        {
            string prefix = $"DEMO-{project.ProjectCode}";
            DateTime day = today;

            async Task<ProjectTask> EnsureTaskAsync(string suffix, string title, int startOffset, int endOffset, int progress, ProjectTaskStatus status, int? parentId = null, int? predecessorId = null)
            {
                string key = $"{prefix}-{suffix}";
                var task = await context.ProjectTasks.FirstOrDefaultAsync(existing => existing.ProjectId == project.Id && existing.Title == key);
                if (task != null)
                {
                    return task;
                }

                task = new ProjectTask
                {
                    ProjectId = project.Id,
                    Title = key,
                    Description = title,
                    StartDate = day.AddDays(startOffset),
                    EndDate = day.AddDays(endOffset),
                    ProgressPercentage = progress,
                    Status = status,
                    ParentId = parentId,
                    PredecessorId = predecessorId
                };
                await context.ProjectTasks.AddAsync(task);
                await context.SaveChangesAsync();
                return task;
            }

            var phase1 = await EnsureTaskAsync("1", "Hazırlık ve temel imalatları", -120, 15, 55, ProjectTaskStatus.DevamEdiyor);
            var phase2 = await EnsureTaskAsync("2", "Taşıyıcı sistem imalatları", -10, 60, 25, ProjectTaskStatus.DevamEdiyor);
            var phase3 = await EnsureTaskAsync("3", "Tesisat ve ince işler", 20, 120, 0, ProjectTaskStatus.Baslamadi);

            var group1 = await EnsureTaskAsync("1.1", "Hafriyat ve zemin hazırlığı", -120, -61, 100, ProjectTaskStatus.Tamamlandi, phase1.Id);
            var group2 = await EnsureTaskAsync("1.2", "Temel ve bodrum işleri", -60, 15, 70, ProjectTaskStatus.DevamEdiyor, phase1.Id);
            var group3 = await EnsureTaskAsync("2.1", "Kolon, kiriş ve döşeme işleri", -10, 60, 25, ProjectTaskStatus.DevamEdiyor, phase2.Id);
            var group4 = await EnsureTaskAsync("3.1", "Mekanik ve elektrik tesisatı", 20, 120, 0, ProjectTaskStatus.Baslamadi, phase3.Id);

            var excavation = await EnsureTaskAsync("1.1.1", "Kazı ve iksa imalatı", -120, -91, 100, ProjectTaskStatus.Tamamlandi, group1.Id);
            await EnsureTaskAsync("1.1.2", "Grobeton ve saha drenajı", -90, -61, 100, ProjectTaskStatus.Tamamlandi, group1.Id, excavation.Id);
            var rebar = await EnsureTaskAsync("1.2.1", "Temel donatı montajı", -60, -30, 100, ProjectTaskStatus.Tamamlandi, group2.Id);
            await EnsureTaskAsync("1.2.2", "Temel beton dökümü", -29, -1, 65, ProjectTaskStatus.DevamEdiyor, group2.Id, rebar.Id);
            await EnsureTaskAsync("2.1.1", "Kat kalıp ve beton imalatı", -10, 20, 25, ProjectTaskStatus.DevamEdiyor, group3.Id);
            await EnsureTaskAsync("3.1.1", "Tesisat testleri ve devreye alma", 20, 60, 0, ProjectTaskStatus.Baslamadi, group4.Id);
        }
    }

    private static async Task SeedSubcontractorsAndContractsAsync(AppDbContext context)
    {
        var subcontractorDefinitions = new (string Name, string Contact, string Trade, string City)[]
        {
            ("Pera Alçıpan Boya Uygulama Ltd. Şti.", "Egehan Koç", "Alçıpan ve boya", "Ankara"),
            ("Doruk Çelik Montaj Sanayi Ltd. Şti.", "Sarp Yalçın", "Çelik imalat ve montaj", "Bursa"),
            ("Bereket Hafriyat Taahhüt Ltd. Şti.", "Arda Erdem", "Hafriyat", "Antalya")
        };

        int taxIndex = 8;
        int phoneIndex = 1;
        foreach (var item in subcontractorDefinitions)
        {
            if (await context.Subcontractors.AnyAsync(subcontractor => subcontractor.CompanyName == item.Name))
            {
                continue;
            }

            string taxNumber;
            do
            {
                taxNumber = BuildSyntheticVkn(taxIndex++);
            }
            while (await context.Subcontractors.AnyAsync(subcontractor => subcontractor.TaxNumber == taxNumber) ||
                   await context.Suppliers.AnyAsync(supplier => supplier.TaxNumber == taxNumber));

            await context.Subcontractors.AddAsync(new Subcontractor
            {
                CompanyName = item.Name,
                ContactPerson = item.Contact,
                PhoneNumber = $"055500000{phoneIndex++:00}",
                Email = $"iletisim{taxIndex}@ornek-firma.local",
                TaxOffice = $"{item.City} Merkez",
                TaxNumber = taxNumber,
                TradeCategory = item.Trade,
                Address = item.City,
                IsActive = true
            });
            await context.SaveChangesAsync();
        }

        DateTime today = DateTime.Today;
        var contracts = new (string Number, string Title, string ProjectCode, string SubcontractorName, int StartOffset, int EndOffset)[]
        {
            ("SZL-DEMO-004", "Alçıpan Bölme ve Boya İşleri", "SNT-ANK-03", subcontractorDefinitions[0].Name, -90, 150),
            ("SZL-DEMO-005", "Çelik Çatı ve Platform İmalatları", "SNT-BRS-04", subcontractorDefinitions[1].Name, -60, 180),
            ("SZL-DEMO-006", "Saha Hafriyat ve Nakliye İşleri", "SNT-ANT-05", subcontractorDefinitions[2].Name, -120, 45),
            ("SZL-DEMO-007", "Mekanik Tesisat Montajı", "SNT-ANK-03", "Marmara Mekanik & İklimlendirme Ltd. Şti.", -45, 210)
        };

        foreach (var definition in contracts)
        {
            var project = await context.Projects.FirstOrDefaultAsync(item => item.ProjectCode == definition.ProjectCode);
            var subcontractor = await context.Subcontractors.FirstOrDefaultAsync(item => item.CompanyName == definition.SubcontractorName);
            if (project == null || subcontractor == null)
            {
                throw new InvalidOperationException($"'{definition.Number}' sözleşmesi için şantiye veya taşeron bulunamadı.");
            }

            var contract = await context.Contracts.FirstOrDefaultAsync(item => item.ContractNumber == definition.Number);
            if (contract == null)
            {
                contract = new Contract
                {
                    ProjectId = project.Id,
                    SubcontractorId = subcontractor.Id,
                    ContractNumber = definition.Number,
                    Title = definition.Title,
                    StartDate = today.AddDays(definition.StartOffset),
                    EndDate = today.AddDays(definition.EndOffset),
                    Status = ContractStatus.Yururlukte,
                    RetentionRate = 5m
                };
                await context.Contracts.AddAsync(contract);
                await context.SaveChangesAsync();
            }

            var itemDefinitions = definition.Number switch
            {
                "SZL-DEMO-004" => new (string Description, string Unit, decimal Quantity, decimal UnitPrice)[]
                {
                    ("Metal karkas bölme duvar imalatı", "m2", 1800m, 420m),
                    ("Yangına dayanıklı alçıpan kaplama", "m2", 2400m, 185m),
                    ("Derz bandı ve saten alçı uygulaması", "m2", 3600m, 95m),
                    ("Astar ve iç cephe boya uygulaması", "m2", 5200m, 78m),
                    ("Asma tavan taşıyıcı sistemi", "m2", 1250m, 310m)
                },
                "SZL-DEMO-005" => new (string Description, string Unit, decimal Quantity, decimal UnitPrice)[]
                {
                    ("Çelik çatı ana taşıyıcı imalatı", "Ton", 48m, 68500m),
                    ("Çelik makas ve aşık montajı", "Ton", 32m, 72000m),
                    ("Platform korkuluk ve merdivenleri", "Metre", 680m, 1850m),
                    ("Cıvatalı birleşim ve saha kaynağı", "Adet", 950m, 420m)
                },
                "SZL-DEMO-006" => new (string Description, string Unit, decimal Quantity, decimal UnitPrice)[]
                {
                    ("Genel saha kazısı ve yükleme", "m3", 8200m, 165m),
                    ("Uygun zemin dolgu ve serme", "m3", 4600m, 210m),
                    ("Kırmataş temel tabakası", "m3", 1900m, 490m),
                    ("Hafriyat nakliyesi", "Sefer", 740m, 1250m),
                    ("Saha tesviye ve sıkıştırma", "m2", 6800m, 42m)
                },
                _ => new (string Description, string Unit, decimal Quantity, decimal UnitPrice)[]
                {
                    ("PPRC temiz su hattı montajı", "Metre", 3800m, 125m),
                    ("PVC atık su kolonu montajı", "Metre", 1600m, 185m),
                    ("Yangın tesisatı borulaması", "Metre", 2100m, 245m),
                    ("Pompa ve kolektör grubu montajı", "Adet", 12m, 18500m),
                    ("Basınç testi ve devreye alma", "Sistem", 8m, 12000m)
                }
            };

            for (int i = 0; i < itemDefinitions.Length; i++)
            {
                var item = itemDefinitions[i];
                string positionNumber = $"{definition.Number}-P{i + 1:00}";
                bool itemExists = await context.ContractItems.AnyAsync(existing => existing.ContractId == contract.Id && existing.PozNo == positionNumber);
                if (!itemExists)
                {
                    await context.ContractItems.AddAsync(new ContractItem
                    {
                        ContractId = contract.Id,
                        PozNo = positionNumber,
                        Description = item.Description,
                        Unit = item.Unit,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = item.Quantity * item.UnitPrice
                    });
                }
            }

            await context.SaveChangesAsync();
            contract.TotalAmount = await context.ContractItems
                .Where(item => item.ContractId == contract.Id)
                .SumAsync(item => item.TotalPrice);
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedProgressPaymentsAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var contracts = await context.Contracts
            .Include(contract => contract.Items)
            .OrderBy(contract => contract.ContractNumber)
            .ToListAsync();

        foreach (var contract in contracts)
        {
            for (int paymentNumber = 1; paymentNumber <= 2; paymentNumber++)
            {
                var payment = await context.ProgressPayments.FirstOrDefaultAsync(item =>
                    item.ContractId == contract.Id && item.PaymentNumber == paymentNumber);
                if (payment == null)
                {
                    payment = new ProgressPayment
                    {
                        ProjectId = contract.ProjectId,
                        SubcontractorId = contract.SubcontractorId,
                        ContractId = contract.Id,
                        PaymentNumber = paymentNumber,
                        Period = today.AddMonths(paymentNumber - 3).ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                        Status = paymentNumber == 1 ? ProgressPaymentStatus.Odendi : ProgressPaymentStatus.Onaylandi,
                        VatRate = 20m
                    };
                    await context.ProgressPayments.AddAsync(payment);
                    await context.SaveChangesAsync();
                }

                var existingItemIds = await context.ProgressPaymentItems
                    .Where(item => item.ProgressPaymentId == payment.Id && item.ContractItemId.HasValue)
                    .Select(item => item.ContractItemId!.Value)
                    .ToListAsync();
                var priorCumulativeItems = await context.ProgressPaymentItems
                    .Where(item => item.ProgressPaymentId != payment.Id &&
                                   item.ContractItemId.HasValue &&
                                   contract.Items.Select(contractItem => contractItem.Id).Contains(item.ContractItemId.Value) &&
                                   item.ProgressPayment!.PaymentNumber < paymentNumber &&
                                   (item.ProgressPayment.Status == ProgressPaymentStatus.Onaylandi || item.ProgressPayment.Status == ProgressPaymentStatus.Odendi))
                    .ToListAsync();

                foreach (var contractItem in contract.Items)
                {
                    if (existingItemIds.Contains(contractItem.Id))
                    {
                        continue;
                    }

                    decimal previousCumulative = priorCumulativeItems
                        .Where(item => item.ContractItemId == contractItem.Id)
                        .Select(item => item.CumulativeQuantity)
                        .DefaultIfEmpty(0m)
                        .Max();
                    decimal desiredCumulative = Math.Round(contractItem.Quantity * (paymentNumber == 1 ? 0.30m : 0.55m), 2);
                    decimal cumulative = Math.Max(previousCumulative, desiredCumulative);
                    if (cumulative <= previousCumulative && previousCumulative < contractItem.Quantity)
                    {
                        cumulative = Math.Min(contractItem.Quantity, previousCumulative + Math.Max(0.01m, contractItem.Quantity * 0.05m));
                    }

                    decimal quantity = cumulative - previousCumulative;
                    await context.ProgressPaymentItems.AddAsync(new ProgressPaymentItem
                    {
                        ProgressPaymentId = payment.Id,
                        ContractItemId = contractItem.Id,
                        PozNo = contractItem.PozNo,
                        Description = contractItem.Description,
                        PreviousCumulativeQuantity = previousCumulative,
                        CumulativeQuantity = cumulative,
                        Quantity = quantity,
                        Unit = contractItem.Unit,
                        UnitPrice = contractItem.UnitPrice,
                        TotalPrice = Math.Round(quantity * contractItem.UnitPrice, 2)
                    });
                }

                await context.SaveChangesAsync();
                var paymentItems = await context.ProgressPaymentItems
                    .Where(item => item.ProgressPaymentId == payment.Id)
                    .ToListAsync();
                payment.GrossAmount = paymentItems.Sum(item => item.TotalPrice);
                payment.TotalDeductions = Math.Round(payment.GrossAmount * 0.05948m, 2);
                payment.VatAmount = Math.Round(payment.GrossAmount * payment.VatRate / 100m, 2);
                payment.NetAmount = payment.GrossAmount - payment.TotalDeductions + payment.VatAmount;
                await context.SaveChangesAsync();
            }
        }
    }

    private static async Task SeedEmployeesAttendanceAndAdvancesAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var names = new (string FirstName, string LastName)[]
        {
            ("Mert", "Kara"), ("Onur", "Erdem"), ("Deniz", "Acar"), ("Barış", "Güneş"), ("Kaan", "Özkan"),
            ("Eren", "Yalçın"), ("Aras", "Şimşek"), ("Bora", "Polat"), ("Umut", "Kurt"), ("Tuna", "Avcı"),
            ("Kerem", "Kılıç"), ("Oğuz", "Yalçınkaya"), ("Tolga", "Akın"), ("Cihan", "Eroğlu"), ("Furkan", "Keskin"),
            ("Batuhan", "Aktaş"), ("Yasin", "Çakır"), ("Volkan", "Özer"), ("Serhat", "Bulut"), ("Alper", "Aydın"),
            ("Sami", "Karaca"), ("Eray", "Doğan"), ("Gökhan", "Tekin"), ("Orhan", "Duman"), ("Hakan", "Taş"),
            ("Berk", "Kaplan"), ("Ulaş", "Arslan"), ("Efe", "Yılmaz"), ("Yiğit", "Güler"), ("Özgür", "Sezer"),
            ("Cemil", "Yüce"), ("Emir", "Turan"), ("Okan", "Ekinci"), ("Kadir", "Toprak"), ("Sinan", "Sönmez"),
            ("Levent", "Çelik"), ("Mahir", "Bayram"), ("Serkan", "Baş"), ("Ahmet", "Işık"), ("Fırat", "Çalışkan"),
            ("Taylan", "Şen"), ("Murat", "Öztürk"), ("Kubilay", "Özdemir"), ("Berkay", "Şahin"), ("Hüseyin", "Altın"),
            ("Kemal", "Gök"), ("İlker", "Başaran"), ("Erdem", "Güven"), ("Sercan", "Alkan"), ("Rıza", "Karabulut")
        };
        string[] titles = ["Formen", "Usta", "Kalfa", "Kalıpçı", "Demirci", "Elektrikçi", "Tesisatçı", "Operatör", "İşçi", "Güvenlik"];
        decimal[] wages = [2600m, 2200m, 1900m, 1850m, 1950m, 2100m, 2150m, 2700m, 1500m, 1600m];
        var projects = await context.Projects.OrderBy(project => project.ProjectCode).ToListAsync();
        var subcontractors = await context.Subcontractors.OrderBy(subcontractor => subcontractor.Id).ToListAsync();
        var employees = await context.Employees.OrderBy(employee => employee.Id).ToListAsync();
        var projectCounts = projects.ToDictionary(project => project.Id, project => employees.Count(employee => employee.ProjectId == project.Id));
        var usedIdentityNumbers = employees.Select(employee => employee.IdentityNumber).ToHashSet(StringComparer.Ordinal);
        var assignedSubcontractorCount = employees.Count(employee => employee.SubcontractorId.HasValue);
        int identityIndex = 21;
        int newEmployeeIndex = 0;

        foreach (var name in names)
        {
            if (employees.Count >= 70)
            {
                break;
            }
            if (employees.Any(employee => employee.FirstName == name.FirstName && employee.LastName == name.LastName))
            {
                continue;
            }

            var project = projects
                .OrderBy(item => projectCounts[item.Id])
                .ThenBy(item => item.ProjectCode)
                .First();
            string identityNumber;
            do
            {
                identityNumber = BuildSyntheticTckn(identityIndex++);
            }
            while (usedIdentityNumbers.Contains(identityNumber));

            int titleIndex = newEmployeeIndex % titles.Length;
            DateTime hireDate = newEmployeeIndex switch
            {
                0 or 1 or 2 => today.AddDays(-180),
                3 => today.AddDays(-7),
                4 => today.AddDays(-16),
                5 => today.AddDays(-25),
                _ => today.AddDays(-90 - (newEmployeeIndex * 11 % 240))
            };
            DateTime? terminationDate = newEmployeeIndex < 3 ? today.AddDays(-20 - newEmployeeIndex * 10) : null;
            int? subcontractorId = assignedSubcontractorCount < 20 && subcontractors.Count > 0
                ? subcontractors[newEmployeeIndex % subcontractors.Count].Id
                : null;

            var employee = new Employee
            {
                FirstName = name.FirstName,
                LastName = name.LastName,
                IdentityNumber = identityNumber,
                PhoneNumber = $"0555{employees.Count + 1:0000000}",
                Email = $"personel{employees.Count + 1}@santiyeys.local",
                Address = $"{project.City} şantiye lojmanları",
                Title = titles[titleIndex],
                DailyWage = wages[titleIndex],
                Team = $"{titles[titleIndex]} Ekibi",
                ProjectId = project.Id,
                SubcontractorId = subcontractorId,
                HireDate = hireDate,
                TerminationDate = terminationDate,
                IsActive = !terminationDate.HasValue
            };
            await context.Employees.AddAsync(employee);
            await context.SaveChangesAsync();

            employees.Add(employee);
            usedIdentityNumbers.Add(identityNumber);
            projectCounts[project.Id]++;
            if (subcontractorId.HasValue)
            {
                assignedSubcontractorCount++;
            }
            newEmployeeIndex++;
        }

        foreach (var project in projects.Where(project => !project.ProjectManagerId.HasValue))
        {
            var manager = employees.FirstOrDefault(employee => employee.ProjectId == project.Id && employee.IsActive);
            if (manager != null)
            {
                project.ProjectManagerId = manager.Id;
            }
        }
        await context.SaveChangesAsync();

        var activeEmployees = employees
            .Where(employee => employee.IsActive && !employee.TerminationDate.HasValue && employee.ProjectId.HasValue)
            .ToList();
        var existingAttendance = (await context.Attendances
            .Select(attendance => new { attendance.EmployeeId, attendance.Date })
            .ToListAsync())
            .Select(item => (item.EmployeeId, item.Date.Date))
            .ToHashSet();
        var random = new Random(42);
        DateTime attendanceStart = new(today.Year, today.Month, 1);
        attendanceStart = attendanceStart.AddMonths(-2);
        var attendanceBatch = new List<Attendance>(500);

        foreach (var project in projects)
        {
            var siteEmployees = activeEmployees.Where(employee => employee.ProjectId == project.Id).OrderBy(employee => employee.Id).ToList();
            for (DateTime date = attendanceStart; date <= today; date = date.AddDays(1))
            {
                var eligibleEmployees = siteEmployees
                    .Where(employee => employee.HireDate.Date <= date.Date && (!employee.TerminationDate.HasValue || employee.TerminationDate.Value.Date >= date.Date))
                    .ToList();
                var missingAttendance = eligibleEmployees
                    .Where(employee => !existingAttendance.Contains((employee.Id, date.Date)))
                    .ToList();
                var weekdayAbsentees = date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday
                    ? missingAttendance.OrderBy(_ => random.Next()).Take(Math.Min(missingAttendance.Count, Math.Max(2, (int)Math.Round(missingAttendance.Count * 0.15m)))).Select(employee => employee.Id).ToHashSet()
                    : new HashSet<int>();

                foreach (var employee in eligibleEmployees)
                {
                    var key = (employee.Id, date.Date);
                    if (!existingAttendance.Add(key))
                    {
                        continue;
                    }

                    AttendanceStatus status;
                    if (date.DayOfWeek == DayOfWeek.Sunday || (date.DayOfWeek == DayOfWeek.Saturday && random.Next(100) < 50))
                    {
                        status = AttendanceStatus.HaftaTatili;
                    }
                    else if (date.DayOfWeek == DayOfWeek.Saturday)
                    {
                        status = AttendanceStatus.Geldi;
                    }
                    else if (weekdayAbsentees.Contains(employee.Id))
                    {
                        AttendanceStatus[] absenceStatuses = [AttendanceStatus.Gelmedi, AttendanceStatus.Izinli, AttendanceStatus.Raporlu, AttendanceStatus.YarimGun];
                        status = absenceStatuses[random.Next(absenceStatuses.Length)];
                    }
                    else
                    {
                        status = AttendanceStatus.Geldi;
                    }

                    decimal overtime = status == AttendanceStatus.Geldi && random.Next(100) < 10
                        ? random.Next(1, 5)
                        : 0m;
                    attendanceBatch.Add(new Attendance
                    {
                        EmployeeId = employee.Id,
                        ProjectId = project.Id,
                        Date = date.Date,
                        Status = status,
                        OvertimeHours = overtime
                    });

                    if (attendanceBatch.Count == 500)
                    {
                        await context.Attendances.AddRangeAsync(attendanceBatch);
                        await context.SaveChangesAsync();
                        attendanceBatch.Clear();
                    }
                }
            }
        }
        if (attendanceBatch.Count > 0)
        {
            await context.Attendances.AddRangeAsync(attendanceBatch);
            await context.SaveChangesAsync();
        }

        var advances = await context.Advances.ToListAsync();
        var employeesWithAdvances = advances.Select(advance => advance.EmployeeId).ToHashSet();
        foreach (var employee in activeEmployees.Where(employee => !employeesWithAdvances.Contains(employee.Id)).OrderBy(employee => employee.Id))
        {
            if (advances.Count >= 20)
            {
                break;
            }

            int advanceIndex = advances.Count;
            DateTime requestDate = today.AddDays(-1 - (advanceIndex * 3 % 55));
            await context.Advances.AddAsync(new Advance
            {
                EmployeeId = employee.Id,
                Amount = 500m + (advanceIndex % 5) * 200m,
                RequestDate = requestDate,
                ApprovalDate = requestDate,
                Status = advanceIndex % 2 == 0 ? AdvanceStatus.Odendi : AdvanceStatus.Onaylandi,
                Description = "Sentetik demo personel avansı"
            });
            await context.SaveChangesAsync();
            advances.Add(new Advance { EmployeeId = employee.Id });
        }
    }

    private static async Task SeedWarehousesSuppliersAndMaterialsAsync(AppDbContext context)
    {
        var projects = await context.Projects.OrderBy(project => project.ProjectCode).ToListAsync();
        var employees = await context.Employees.ToListAsync();
        var warehouseDefinitions = new (string Code, string Name, string Location, string ProjectCode)[]
        {
            ("DEP-ANK-03", "Ankara Eğitim Kampüsü Şantiye Deposu", "Lojistik alanı A", "SNT-ANK-03"),
            ("DEP-BRS-04", "Bursa Sağlık Kompleksi Şantiye Deposu", "Ana giriş yanı", "SNT-BRS-04"),
            ("DEP-ANT-05", "Antalya Lara Şantiye Deposu", "Servis yolu depo sahası", "SNT-ANT-05")
        };

        foreach (var item in warehouseDefinitions)
        {
            if (await context.Warehouses.AnyAsync(warehouse => warehouse.Code == item.Code))
            {
                continue;
            }
            var project = projects.FirstOrDefault(project => project.ProjectCode == item.ProjectCode);
            if (project == null)
            {
                throw new InvalidOperationException($"'{item.Code}' deposu için şantiye bulunamadı.");
            }
            var manager = employees.FirstOrDefault(employee => employee.ProjectId == project.Id && employee.IsActive);
            await context.Warehouses.AddAsync(new Warehouse
            {
                Code = item.Code,
                Name = item.Name,
                ProjectId = project.Id,
                Location = item.Location,
                ManagerEmployeeId = manager?.Id
            });
            await context.SaveChangesAsync();
        }

        if (!await context.Warehouses.AnyAsync(warehouse => warehouse.Code == "DEP-MERKEZ-01"))
        {
            await context.Warehouses.AddAsync(new Warehouse
            {
                Code = "DEP-MERKEZ-01",
                Name = "Merkez Lojistik Deposu",
                Location = "Merkez sevkiyat sahası"
            });
            await context.SaveChangesAsync();
        }

        var supplierDefinitions = new (string Name, string Contact, string Category, string City)[]
        {
            ("Anka Beton ve Çimento Tedarik Ltd. Şti.", "Eylül Arslan", "Çimento ve beton", "Ankara"),
            ("Mavi Marmara Demir Ürünleri A.Ş.", "Doruk Yıldız", "Demir", "Kocaeli"),
            ("Kent Elektrik Malzemeleri Ltd. Şti.", "Işıl Koç", "Elektrik malzemesi", "Bursa"),
            ("Güney Tesisat Sistemleri Ltd. Şti.", "Ege Şahin", "Tesisat", "Antalya"),
            ("Renk Yapı Boya Sanayi Ltd. Şti.", "Alara Demir", "Boya", "İzmir"),
            ("Güven İş Güvenliği Ürünleri Ltd. Şti.", "Mina Aydın", "İş güvenliği", "Ankara")
        };
        int supplierTaxIndex = 11;
        foreach (var item in supplierDefinitions)
        {
            if (await context.Suppliers.AnyAsync(supplier => supplier.CompanyName == item.Name))
            {
                continue;
            }
            string taxNumber;
            do
            {
                taxNumber = BuildSyntheticVkn(supplierTaxIndex++);
            }
            while (await context.Suppliers.AnyAsync(supplier => supplier.TaxNumber == taxNumber) ||
                   await context.Subcontractors.AnyAsync(subcontractor => subcontractor.TaxNumber == taxNumber));

            int supplierIndex = supplierTaxIndex - 11;
            await context.Suppliers.AddAsync(new Supplier
            {
                CompanyName = item.Name,
                ContactPerson = item.Contact,
                PhoneNumber = $"0555100{supplierIndex:0000}",
                Email = $"satis{supplierIndex}@ornek-tedarik.local",
                TaxNumber = taxNumber,
                TaxOffice = $"{item.City} Merkez",
                Address = item.City
            });
            await context.SaveChangesAsync();
        }

        var materialDefinitions = new (string Name, MaterialCategory Category, MaterialUnit Unit, decimal Minimum, decimal Price)[]
        {
            ("C25/30 Pompalı Hazır Beton", MaterialCategory.KabaYapi, MaterialUnit.Metrekup, 45m, 2350m),
            ("C40/50 Yüksek Dayanımlı Beton", MaterialCategory.KabaYapi, MaterialUnit.Metrekup, 30m, 2850m),
            ("Yatay Delikli Tuğla 8.5 cm", MaterialCategory.KabaYapi, MaterialUnit.Adet, 1800m, 6.8m),
            ("Yatay Delikli Tuğla 19 cm", MaterialCategory.KabaYapi, MaterialUnit.Adet, 1400m, 12.5m),
            ("Gazbeton Blok 10 cm", MaterialCategory.KabaYapi, MaterialUnit.Metrekup, 18m, 1720m),
            ("Bims Blok 15 cm", MaterialCategory.KabaYapi, MaterialUnit.Adet, 1200m, 11m),
            ("Beyaz Portland Çimento 42.5", MaterialCategory.KabaYapi, MaterialUnit.Torba, 75m, 255m),
            ("Kaba Duvar Örgü Harcı 25 kg", MaterialCategory.KabaYapi, MaterialUnit.Torba, 90m, 165m),
            ("Hızlı Priz Alan Tamir Harcı 25 kg", MaterialCategory.KabaYapi, MaterialUnit.Torba, 45m, 230m),
            ("Beton Bordür Taşı 70 cm", MaterialCategory.KabaYapi, MaterialUnit.Adet, 160m, 115m),
            ("Nervürlü Donatı Demiri Q6", MaterialCategory.DemirCelik, MaterialUnit.Ton, 8m, 25500m),
            ("Nervürlü Donatı Demiri Q18", MaterialCategory.DemirCelik, MaterialUnit.Ton, 18m, 23800m),
            ("Nervürlü Donatı Demiri Q22", MaterialCategory.DemirCelik, MaterialUnit.Ton, 12m, 23900m),
            ("Nervürlü Donatı Demiri Q25", MaterialCategory.DemirCelik, MaterialUnit.Ton, 10m, 24100m),
            ("Tavlı Bağ Teli 1.2 mm", MaterialCategory.DemirCelik, MaterialUnit.Kilogram, 250m, 42m),
            ("Çelik Hasır Q257", MaterialCategory.DemirCelik, MaterialUnit.Adet, 80m, 1120m),
            ("Sıcak Haddelenmiş Lama 40x5 mm", MaterialCategory.DemirCelik, MaterialUnit.Metre, 140m, 165m),
            ("Köşebent Profil 50x50x5 mm", MaterialCategory.DemirCelik, MaterialUnit.Metre, 110m, 230m),
            ("NYY Enerji Kablosu 4x10 mm2", MaterialCategory.Elektrik, MaterialUnit.Metre, 250m, 185m),
            ("Halojensiz Kablo 3x1.5 mm2", MaterialCategory.Elektrik, MaterialUnit.Metre, 600m, 24m),
            ("PVC Elektrik Borusu 25 mm", MaterialCategory.Elektrik, MaterialUnit.Metre, 350m, 18m),
            ("Galvaniz Kablo Kanalı 100 mm", MaterialCategory.Elektrik, MaterialUnit.Metre, 120m, 245m),
            ("Sıva Altı Priz Mekanizması", MaterialCategory.Elektrik, MaterialUnit.Adet, 180m, 88m),
            ("Vavien Anahtar Mekanizması", MaterialCategory.Elektrik, MaterialUnit.Adet, 90m, 105m),
            ("Topraklama İletkeni 16 mm2", MaterialCategory.Elektrik, MaterialUnit.Metre, 180m, 68m),
            ("Acil Durum LED Armatür 3 Saat", MaterialCategory.Elektrik, MaterialUnit.Adet, 24m, 1350m),
            ("PPRC Kompozit Boru PN20 20 mm", MaterialCategory.MekanikTesisat, MaterialUnit.Metre, 180m, 32m),
            ("PEX Kılıflı Temiz Su Borusu 16 mm", MaterialCategory.MekanikTesisat, MaterialUnit.Metre, 220m, 28m),
            ("PVC Atık Su Borusu Q50", MaterialCategory.MekanikTesisat, MaterialUnit.Metre, 140m, 58m),
            ("Pirinç Küresel Vana 1 inç", MaterialCategory.MekanikTesisat, MaterialUnit.Adet, 35m, 420m),
            ("Panel Radyatör 600x1000 mm", MaterialCategory.MekanikTesisat, MaterialUnit.Adet, 18m, 2650m),
            ("Dalgıç Pis Su Pompası 2.2 kW", MaterialCategory.MekanikTesisat, MaterialUnit.Adet, 3m, 18500m),
            ("Yangın Sprinkler Başlığı 68C", MaterialCategory.MekanikTesisat, MaterialUnit.Adet, 75m, 185m),
            ("Kelepçeli Boru Askı Takımı", MaterialCategory.MekanikTesisat, MaterialUnit.Adet, 120m, 58m),
            ("Neme Dayanıklı Alçıpan Levha 12.5 mm", MaterialCategory.InceYapi, MaterialUnit.Metrekare, 160m, 145m),
            ("Porselen Yer Seramiği 60x60 cm", MaterialCategory.InceYapi, MaterialUnit.Metrekare, 220m, 520m),
            ("Esnek Seramik Yapıştırıcısı C2TES1", MaterialCategory.InceYapi, MaterialUnit.Torba, 110m, 245m),
            ("Çimento Esaslı Derz Dolgusu 5 kg", MaterialCategory.InceYapi, MaterialUnit.Torba, 60m, 125m),
            ("İç Cephe Astarı 15 L", MaterialCategory.InceYapi, MaterialUnit.Adet, 24m, 920m),
            ("Silikonlu Dış Cephe Boyası 15 L", MaterialCategory.InceYapi, MaterialUnit.Adet, 28m, 1850m),
            ("Hazır Saten Alçı 25 kg", MaterialCategory.InceYapi, MaterialUnit.Torba, 80m, 155m),
            ("Makine Sıva Alçısı 35 kg", MaterialCategory.InceYapi, MaterialUnit.Torba, 95m, 175m),
            ("Alçıpan Derz Bandı 90 m", MaterialCategory.InceYapi, MaterialUnit.Adet, 45m, 85m),
            ("Laminat Parke AC4 8 mm", MaterialCategory.InceYapi, MaterialUnit.Metrekare, 180m, 390m),
            ("XPS Isı Yalıtım Levhası 5 cm", MaterialCategory.Yalitim, MaterialUnit.Metrekare, 180m, 245m),
            ("Bitümlü Su Yalıtım Membranı 4 mm", MaterialCategory.Yalitim, MaterialUnit.Metrekare, 210m, 155m),
            ("Taşyünü Cephe Levhası 10 cm", MaterialCategory.Yalitim, MaterialUnit.Metrekare, 150m, 460m),
            ("Kristalize Su Yalıtım Harcı 20 kg", MaterialCategory.Yalitim, MaterialUnit.Torba, 35m, 780m),
            ("Buhar Kesici Polietilen Örtü", MaterialCategory.Yalitim, MaterialUnit.Metrekare, 500m, 12m),
            ("PVC Su Tutucu Bant 20 cm", MaterialCategory.Yalitim, MaterialUnit.Metre, 80m, 185m),
            ("Baret EN 397 Sarı", MaterialCategory.Diger, MaterialUnit.Adet, 20m, 185m),
            ("Reflektörlü İş Yeleği Turuncu", MaterialCategory.Diger, MaterialUnit.Adet, 25m, 145m),
            ("Çelik Burunlu İş Ayakkabısı S3", MaterialCategory.Diger, MaterialUnit.Adet, 15m, 1250m),
            ("Paraşüt Tipi Emniyet Kemeri", MaterialCategory.Diger, MaterialUnit.Adet, 8m, 1850m),
            ("Koruyucu Gözlük Şeffaf", MaterialCategory.Diger, MaterialUnit.Adet, 30m, 95m),
            ("Altı Köşe Somun M16 Galvaniz", MaterialCategory.Diger, MaterialUnit.Adet, 500m, 4.5m),
            ("Çelik Dübel M10x80 mm", MaterialCategory.Diger, MaterialUnit.Adet, 250m, 12m),
            ("Kesme Taşı 230 mm", MaterialCategory.Diger, MaterialUnit.Adet, 40m, 68m),
            ("Silikon Mastik Beyaz 280 ml", MaterialCategory.Kimyasal, MaterialUnit.Adet, 45m, 125m),
            ("Poliüretan Köpük 750 ml", MaterialCategory.Kimyasal, MaterialUnit.Adet, 35m, 185m)
        };

        for (int i = 0; i < materialDefinitions.Length; i++)
        {
            var item = materialDefinitions[i];
            string code = $"MLZ-SEED-{i + 1:000}";
            bool exists = await context.Materials.AnyAsync(material => material.Code == code || material.Name == item.Name);
            if (exists)
            {
                continue;
            }
            await context.Materials.AddAsync(new Material
            {
                Code = code,
                Name = item.Name,
                Category = item.Category,
                Unit = item.Unit,
                MinimumStockLevel = item.Minimum,
                UnitPrice = item.Price,
                Description = "Sentetik örnek katalog kaydı"
            });
            if ((i + 1) % 20 == 0)
            {
                await context.SaveChangesAsync();
            }
        }
        await context.SaveChangesAsync();
    }

    private static async Task SeedStockMovementsAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var projects = await context.Projects.OrderBy(project => project.ProjectCode).ToListAsync();
        var warehouses = await context.Warehouses.ToDictionaryAsync(warehouse => warehouse.Code);
        var materials = await context.Materials.ToDictionaryAsync(material => material.Code);
        var plan = new List<StockMovement>(240);

        void AddMovement(StockMovementType type, int? projectId, Warehouse warehouse, Material material, decimal quantity, int dayOffset, string documentNumber, Warehouse? destination = null)
        {
            plan.Add(new StockMovement
            {
                MovementType = type,
                ProjectId = projectId,
                WarehouseId = warehouse.Id,
                DestinationWarehouseId = destination?.Id,
                MaterialId = material.Id,
                Quantity = quantity,
                UnitPrice = material.UnitPrice,
                TotalAmount = quantity * material.UnitPrice,
                MovementDate = today.AddDays(dayOffset),
                DocumentNumber = documentNumber,
                Description = "Sentetik demo stok hareketi"
            });
        }

        var centralWarehouse = warehouses["DEP-MERKEZ-01"];
        var siteWarehouseCodes = new[] { "DEP-IST-01", "DEP-IZM-02", "DEP-ANK-03", "DEP-BRS-04", "DEP-ANT-05" };
        var centralMaterials = Enumerable.Range(0, 5)
            .Select(index => materials[$"MLZ-SEED-{(index + 2) * 5:000}"])
            .ToList();

        for (int i = 0; i < centralMaterials.Count; i++)
        {
            var material = centralMaterials[i];
            AddMovement(StockMovementType.Giris, null, centralWarehouse, material, 10_000m, -120, $"SEED-STK-C-IN-{i + 1:00}");
            for (int movementIndex = 0; movementIndex < 7; movementIndex++)
            {
                AddMovement(
                    StockMovementType.Cikis,
                    projects[i].Id,
                    centralWarehouse,
                    material,
                    100m,
                    -80 + movementIndex * 3 + i,
                    $"SEED-STK-C-OUT-{i + 1:00}-{movementIndex + 1:00}");
            }
        }

        for (int projectIndex = 0; projectIndex < 5; projectIndex++)
        {
            var project = projects.FirstOrDefault(item => item.ProjectCode == new[] { "SNT-IST-01", "SNT-IZM-02", "SNT-ANK-03", "SNT-BRS-04", "SNT-ANT-05" }[projectIndex]);
            if (project == null)
            {
                throw new InvalidOperationException("Demo stok hareketleri için beklenen beş şantiye bulunamadı.");
            }
            var warehouse = warehouses[siteWarehouseCodes[projectIndex]];
            var siteMaterials = Enumerable.Range(projectIndex * 5 + 6, 5)
                .Select(index => materials[$"MLZ-SEED-{index:000}"])
                .ToList();

            for (int materialIndex = 0; materialIndex < 4; materialIndex++)
            {
                var material = siteMaterials[materialIndex];
                AddMovement(StockMovementType.Giris, project.Id, warehouse, material, material.MinimumStockLevel * 2m, -120, $"SEED-STK-{project.ProjectCode}-IN-{materialIndex + 1:00}");
                for (int movementIndex = 0; movementIndex < 7; movementIndex++)
                {
                    decimal quantity = material.MinimumStockLevel * (movementIndex == 6 ? 0.60m : 0.15m);
                    AddMovement(
                        StockMovementType.Cikis,
                        project.Id,
                        warehouse,
                        material,
                        quantity,
                        -100 + movementIndex * 3 + materialIndex,
                        $"SEED-STK-{project.ProjectCode}-OUT-{materialIndex + 1:00}-{movementIndex + 1:00}");
                }
            }

            var replenishedMaterial = siteMaterials[4];
            AddMovement(StockMovementType.Giris, project.Id, warehouse, replenishedMaterial, replenishedMaterial.MinimumStockLevel * 3m, -120, $"SEED-STK-{project.ProjectCode}-IN-05");
            for (int movementIndex = 0; movementIndex < 5; movementIndex++)
            {
                AddMovement(
                    StockMovementType.Cikis,
                    project.Id,
                    warehouse,
                    replenishedMaterial,
                    replenishedMaterial.MinimumStockLevel * 0.20m,
                    -90 + movementIndex * 3,
                    $"SEED-STK-{project.ProjectCode}-OUT-05-{movementIndex + 1:00}");
            }

            for (int transferIndex = 0; transferIndex < 2; transferIndex++)
            {
                AddMovement(
                    StockMovementType.Transfer,
                    project.Id,
                    centralWarehouse,
                    replenishedMaterial,
                    10m,
                    -110 + transferIndex,
                    $"SEED-STK-XFER-{project.ProjectCode}-{transferIndex + 1:00}",
                    warehouse);
            }
        }

        var existingDocuments = await context.StockMovements
            .Where(movement => movement.DocumentNumber != null)
            .Select(movement => movement.DocumentNumber!)
            .ToHashSetAsync();
        var missingMovements = plan
            .Where(movement => !existingDocuments.Contains(movement.DocumentNumber!))
            .OrderBy(movement => movement.MovementDate)
            .ThenBy(movement => movement.DocumentNumber)
            .ToList();

        for (int index = 0; index < missingMovements.Count; index += 100)
        {
            await context.StockMovements.AddRangeAsync(missingMovements.Skip(index).Take(100));
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedProcurementAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var requester = await context.Users.FirstOrDefaultAsync(user => user.Username == "sefi_mehmet");
        if (requester == null)
        {
            throw new InvalidOperationException("Demo satın alma kayıtları için 'sefi_mehmet' kullanıcısı bulunamadı.");
        }

        var requestDefinitions = new (string Number, string ProjectCode, string MaterialCode, decimal Quantity, PurchaseRequestStatus Status)[]
        {
            ("PR-REL-SEED-001", "SNT-IST-01", "MLZ-SEED-001", 42m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-002", "SNT-IZM-02", "MLZ-SEED-012", 18m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-003", "SNT-ANK-03", "MLZ-SEED-019", 240m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-004", "SNT-BRS-04", "MLZ-SEED-027", 160m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-005", "SNT-ANT-05", "MLZ-SEED-035", 90m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-006", "SNT-IST-01", "MLZ-SEED-046", 120m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-007", "SNT-IZM-02", "MLZ-SEED-051", 35m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-008", "SNT-ANK-03", "MLZ-SEED-056", 220m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-009", "SNT-BRS-04", "MLZ-SEED-041", 75m, PurchaseRequestStatus.Onaylandi),
            ("PR-REL-SEED-010", "SNT-ANT-05", "MLZ-SEED-060", 24m, PurchaseRequestStatus.Taslak)
        };

        for (int i = 0; i < requestDefinitions.Length; i++)
        {
            var definition = requestDefinitions[i];
            var project = await context.Projects.FirstOrDefaultAsync(item => item.ProjectCode == definition.ProjectCode);
            var material = await context.Materials.FirstOrDefaultAsync(item => item.Code == definition.MaterialCode);
            if (project == null || material == null)
            {
                throw new InvalidOperationException($"'{definition.Number}' talebi için şantiye veya malzeme bulunamadı.");
            }

            var request = await context.PurchaseRequests.FirstOrDefaultAsync(item => item.RequestNumber == definition.Number);
            if (request == null)
            {
                request = new PurchaseRequest
                {
                    ProjectId = project.Id,
                    RequestNumber = definition.Number,
                    RequestedByUserId = requester.Id,
                    RequestDate = today.AddDays(-20 + i),
                    RequiredDate = today.AddDays(10 + i),
                    Status = definition.Status,
                    Description = "Sentetik demo satın alma talebi"
                };
                await context.PurchaseRequests.AddAsync(request);
                await context.SaveChangesAsync();
            }

            if (!await context.PurchaseRequestItems.AnyAsync(item => item.PurchaseRequestId == request.Id && item.MaterialId == material.Id))
            {
                await context.PurchaseRequestItems.AddAsync(new PurchaseRequestItem
                {
                    PurchaseRequestId = request.Id,
                    MaterialId = material.Id,
                    RequestedQuantity = definition.Quantity,
                    Unit = material.Unit.ToString(),
                    Description = "Şantiye saha ihtiyacı"
                });
                await context.SaveChangesAsync();
            }
        }

        var orderDefinitions = new (string Number, string? RequestNumber, string ProjectCode, int SupplierIndex, string DirectMaterialCode, decimal DirectQuantity, PurchaseOrderStatus Status)[]
        {
            ("PO-REL-SEED-001", "PR-REL-SEED-001", "SNT-IST-01", 0, "", 0m, PurchaseOrderStatus.KismiTeslim),
            ("PO-REL-SEED-002", "PR-REL-SEED-002", "SNT-IZM-02", 1, "", 0m, PurchaseOrderStatus.KismiTeslim),
            ("PO-REL-SEED-003", "PR-REL-SEED-003", "SNT-ANK-03", 2, "", 0m, PurchaseOrderStatus.Tamamlandi),
            ("PO-REL-SEED-004", "PR-REL-SEED-004", "SNT-BRS-04", 3, "", 0m, PurchaseOrderStatus.Tamamlandi),
            ("PO-REL-SEED-005", "PR-REL-SEED-005", "SNT-ANT-05", 4, "", 0m, PurchaseOrderStatus.TedarikciyeGonderildi),
            ("PO-REL-SEED-006", "PR-REL-SEED-006", "SNT-IST-01", 5, "", 0m, PurchaseOrderStatus.TedarikciyeGonderildi),
            ("PO-REL-SEED-007", null, "SNT-ANT-05", 6, "MLZ-SEED-031", 80m, PurchaseOrderStatus.Iptal)
        };
        var suppliers = await context.Suppliers.OrderBy(supplier => supplier.Id).ToListAsync();
        var projects = await context.Projects.ToDictionaryAsync(project => project.ProjectCode);

        for (int i = 0; i < orderDefinitions.Length; i++)
        {
            var definition = orderDefinitions[i];
            if (definition.SupplierIndex >= suppliers.Count)
            {
                throw new InvalidOperationException($"'{definition.Number}' siparişi için tedarikçi bulunamadı.");
            }
            var project = projects[definition.ProjectCode];
            var order = await context.PurchaseOrders.FirstOrDefaultAsync(item => item.OrderNumber == definition.Number);
            if (order == null)
            {
                int? requestId = null;
                if (definition.RequestNumber != null)
                {
                    var request = await context.PurchaseRequests.FirstAsync(item => item.RequestNumber == definition.RequestNumber);
                    requestId = request.Id;
                    if (request.Status == PurchaseRequestStatus.Onaylandi)
                    {
                        request.Status = PurchaseRequestStatus.SipariseDonustu;
                    }
                }

                order = new PurchaseOrder
                {
                    OrderNumber = definition.Number,
                    PurchaseRequestId = requestId,
                    SupplierId = suppliers[definition.SupplierIndex].Id,
                    OrderDate = today.AddDays(-12 + i),
                    ExpectedDeliveryDate = today.AddDays(-4 + i),
                    Status = definition.Status,
                    DeliveryAddress = $"{project.City} şantiye deposu"
                };
                await context.PurchaseOrders.AddAsync(order);
                await context.SaveChangesAsync();
            }

            var orderItem = await context.PurchaseOrderItems.FirstOrDefaultAsync(item => item.PurchaseOrderId == order.Id);
            if (orderItem == null)
            {
                Material material;
                decimal quantity;
                if (definition.RequestNumber != null)
                {
                    var request = await context.PurchaseRequests.FirstAsync(item => item.RequestNumber == definition.RequestNumber);
                    var requestItem = await context.PurchaseRequestItems
                        .Include(item => item.Material)
                        .FirstAsync(item => item.PurchaseRequestId == request.Id);
                    material = requestItem.Material;
                    quantity = requestItem.RequestedQuantity;
                }
                else
                {
                    material = await context.Materials.FirstAsync(item => item.Code == definition.DirectMaterialCode);
                    quantity = definition.DirectQuantity;
                }

                orderItem = new PurchaseOrderItem
                {
                    PurchaseOrderId = order.Id,
                    MaterialId = material.Id,
                    Quantity = quantity,
                    UnitPrice = material.UnitPrice,
                    TotalPrice = quantity * material.UnitPrice
                };
                await context.PurchaseOrderItems.AddAsync(orderItem);
                order.TotalAmount = orderItem.TotalPrice;
                await context.SaveChangesAsync();
            }

            decimal deliveredQuantity = definition.Status switch
            {
                PurchaseOrderStatus.KismiTeslim => Math.Round(orderItem.Quantity * 0.40m, 2),
                PurchaseOrderStatus.Tamamlandi => orderItem.Quantity,
                _ => 0m
            };
            if (deliveredQuantity > orderItem.Quantity)
            {
                deliveredQuantity = orderItem.Quantity;
            }
            if (deliveredQuantity > 0)
            {
                var deliveryNumber = $"SEED-DEL-{definition.Number}";
                var delivery = await context.StockMovements.FirstOrDefaultAsync(item => item.DocumentNumber == deliveryNumber);
                if (delivery == null)
                {
                    var warehouse = await context.Warehouses.FirstAsync(item => item.ProjectId == project.Id);
                    await context.StockMovements.AddAsync(new StockMovement
                    {
                        MovementType = StockMovementType.Giris,
                        ProjectId = project.Id,
                        WarehouseId = warehouse.Id,
                        MaterialId = orderItem.MaterialId,
                        Quantity = deliveredQuantity,
                        UnitPrice = orderItem.UnitPrice,
                        TotalAmount = deliveredQuantity * orderItem.UnitPrice,
                        MovementDate = today.AddDays(-4 + i),
                        DocumentNumber = deliveryNumber,
                        Description = $"{definition.Number} siparişinin demo teslimatı"
                    });
                }
                orderItem.DeliveredQuantity = deliveredQuantity;
                order.Status = definition.Status;
                await context.SaveChangesAsync();
            }
        }
    }

    private static async Task SeedDailyReportsAsync(AppDbContext context)
    {
        DateTime today = DateTime.Today;
        var preparer = await context.Users.FirstOrDefaultAsync(user => user.Username == "sefi_mehmet");
        if (preparer == null)
        {
            throw new InvalidOperationException("Günlük rapor seed verisi için 'sefi_mehmet' kullanıcısı bulunamadı.");
        }

        string[] weatherConditions = ["Güneşli", "Parçalı bulutlu", "Yağmurlu", "Kapalı", "Rüzgarlı"];
        string[] workSummaries =
        [
            "Kalıp ve donatı imalatları onaylı iş programına uygun biçimde sürdürüldü.",
            "Elektrik ve mekanik tesisat hatlarında saha montajı ve kalite kontrolleri yapıldı.",
            "Duvar, sıva ve ince iş ekipleri planlanan mahallerde çalıştı.",
            "Beton dökümü öncesi hazırlık, numune alma ve kür işlemleri tamamlandı.",
            "Saha düzenleme, malzeme kabulü ve iş güvenliği kontrolleri gerçekleştirildi."
        ];
        var random = new Random(42);
        var projects = await context.Projects.OrderBy(project => project.ProjectCode).ToListAsync();

        foreach (var project in projects)
        {
            int reportCount = await context.DailyReports.CountAsync(report => report.ProjectId == project.Id);
            for (int dayOffset = 20; dayOffset >= 0 && reportCount < 6; dayOffset--)
            {
                DateTime reportDate = today.AddDays(-dayOffset);
                if (await context.DailyReports.AnyAsync(report => report.ProjectId == project.Id && report.ReportDate == reportDate))
                {
                    continue;
                }

                int workersCount = await context.Attendances.CountAsync(attendance =>
                    attendance.ProjectId == project.Id &&
                    attendance.Date == reportDate &&
                    attendance.Status == AttendanceStatus.Geldi);
                int recordIndex = reportCount + 1;
                await context.DailyReports.AddAsync(new DailyReport
                {
                    ProjectId = project.Id,
                    ReportDate = reportDate,
                    WeatherCondition = weatherConditions[random.Next(weatherConditions.Length)],
                    Temperature = random.Next(-2, 19),
                    TotalWorkersCount = workersCount,
                    WorkDoneSummary = workSummaries[(recordIndex + project.Id) % workSummaries.Length],
                    IssuesAndBlockers = recordIndex % 3 == 0 ? "Malzeme sevkiyatındaki kısa gecikme saha planlamasıyla giderildi." : null,
                    SafetyNotes = "Günlük toolbox bilgilendirmesi yapıldı; kişisel koruyucu donanım kontrolleri tamamlandı.",
                    PreparedByUserId = preparer.Id
                });
                await context.SaveChangesAsync();
                reportCount++;
            }
        }
    }

    private static string BuildSyntheticVkn(int index)
    {
        int[] d = new int[10];
        d[0] = 1 + (index % 8);
        d[8] = index % 10;

        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int tmp = (d[i] + (9 - i)) % 10;
            int pow = (1 << (9 - i)) % 9;
            sum += tmp == 9 ? 9 : (tmp * pow) % 9;
        }

        d[9] = (10 - (sum % 10)) % 10;
        return string.Concat(d);
    }

    private static string BuildSyntheticTckn(int index)
    {
        int[] d = new int[11];
        d[0] = 1 + (index % 8);
        d[1] = (index / 10) % 10;
        d[7] = (index / 100) % 10;
        d[8] = index % 10;

        int oddSum = d[0] + d[2] + d[4] + d[6] + d[8];
        int evenSum = d[1] + d[3] + d[5] + d[7];
        d[9] = ((oddSum * 7 - evenSum) % 10 + 10) % 10;

        int sum10 = 0;
        for (int i = 0; i < 10; i++) sum10 += d[i];
        d[10] = sum10 % 10;

        return string.Concat(d);
    }
}
