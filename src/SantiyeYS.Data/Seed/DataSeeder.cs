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
        // 1. Rolleri ekle
        if (!await context.Roles.AnyAsync())
        {
            var roles = new List<Role>
            {
                new() { Name = "Admin", Description = "Sistem Yöneticisi - Tüm modüllere tam erişim" },
                new() { Name = "SantiyeSefi", Description = "Şantiye Şefi - Saha operasyonları, görevler ve günlük raporlar" },
                new() { Name = "Muhasebe", Description = "Muhasebe & Finans - Bütçe, hakediş ve masraf yönetimi" },
                new() { Name = "DepoSorumlusu", Description = "Depo & Satın Alma - Malzeme giriş/çıkış ve stok takibi" },
                new() { Name = "ISGUzmani", Description = "İş Sağlığı ve Güvenliği - İSG olayları, eğitimler ve KKD zimmet" }
            };

            await context.Roles.AddRangeAsync(roles);
            await context.SaveChangesAsync();
        }

        // 2. Kullanıcıları ekle
        if (!await context.Users.AnyAsync())
        {
            var adminRole = await context.Roles.FirstAsync(r => r.Name == "Admin");
            var sefiRole = await context.Roles.FirstAsync(r => r.Name == "SantiyeSefi");
            var muhasebeRole = await context.Roles.FirstAsync(r => r.Name == "Muhasebe");
            var depoRole = await context.Roles.FirstAsync(r => r.Name == "DepoSorumlusu");
            var isgRole = await context.Roles.FirstAsync(r => r.Name == "ISGUzmani");

            var (hash, salt) = PasswordHasher.HashPassword(DefaultDemoPassword);

            var users = new List<User>
            {
                new()
                {
                    Username = "admin",
                    FullName = "Ahmet Yılmaz",
                    Email = "ahmet.yilmaz@santiyeye.local",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = adminRole.Id,
                    IsActive = true
                },
                new()
                {
                    Username = "sefi_mehmet",
                    FullName = "Mehmet Demir",
                    Email = "mehmet.demir@santiyeye.local",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = sefiRole.Id,
                    IsActive = true
                },
                new()
                {
                    Username = "muhasebe_ayse",
                    FullName = "Ayşe Kaya",
                    Email = "ayse.kaya@santiyeye.local",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = muhasebeRole.Id,
                    IsActive = true
                },
                new()
                {
                    Username = "depo_can",
                    FullName = "Can Öztürk",
                    Email = "can.ozturk@santiyeye.local",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = depoRole.Id,
                    IsActive = true
                },
                new()
                {
                    Username = "isg_zeynep",
                    FullName = "Zeynep Çelik",
                    Email = "zeynep.celik@santiyeye.local",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    RoleId = isgRole.Id,
                    IsActive = true
                }
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }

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
                    Status = ProjectStatus.DevamEdiyor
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
                    Status = ProjectStatus.DevamEdiyor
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

        // 6. Depoları ve Stok Hareketlerini Ekle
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

            // Örnek stok hareketleri
            var mat1 = await context.Materials.FirstAsync(m => m.Code == "MLZ-KBA-01");
            var matDemir = await context.Materials.FirstAsync(m => m.Code == "MLZ-DMR-04");
            var matCimento = await context.Materials.FirstAsync(m => m.Code == "MLZ-KBA-03");

            var stockMovements = new List<StockMovement>
            {
                new()
                {
                    MovementType = StockMovementType.Giris,
                    ProjectId = project1.Id,
                    WarehouseId = warehouses[0].Id,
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
                    WarehouseId = warehouses[0].Id,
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
                    WarehouseId = warehouses[0].Id,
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
                    WarehouseId = warehouses[1].Id,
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

        // 7. Örnek Görevleri (WBS Hiyerarşik) Ekle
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

            await context.ProjectTasks.AddRangeAsync(subTask1, subTask2, subTask3);
            await context.SaveChangesAsync();
        }
    }
}
