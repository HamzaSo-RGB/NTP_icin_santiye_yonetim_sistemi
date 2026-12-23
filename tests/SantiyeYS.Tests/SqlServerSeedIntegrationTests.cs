using Microsoft.EntityFrameworkCore;
using SantiyeYS.Data.Context;
using SantiyeYS.Data.Seed;

namespace SantiyeYS.Tests;

/// <summary>
/// Gerçek SQL Server LocalDB kısıtlarını (yabancı anahtar, benzersiz indeks, NULL, taşma) doğrulayan entegrasyon testleri.
/// </summary>
public class SqlServerSeedIntegrationTests
{
    [Fact]
    public async Task LocalDb_MigrateAndSeed_Twice_EnforcesConstraintsAndIsIdempotent()
    {
        string dbName = $"SantiyeYS_Test_{Guid.NewGuid():N}";
        string connectionString =
            $"Server=(localdb)\\mssqllocaldb;Database={dbName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new AppDbContext(options);
        try
        {
            await context.Database.MigrateAsync();
            await DataSeeder.SeedAsync(context);

            int empCount1 = await context.Employees.CountAsync();
            int subEmpCount1 = await context.Employees.CountAsync(e => e.SubcontractorId != null);
            int attCount1 = await context.Attendances.CountAsync();
            int advCount1 = await context.Advances.CountAsync();
            int taskCount1 = await context.ProjectTasks.CountAsync();

            Assert.True(empCount1 >= 20, $"Beklenen Employees >= 20, bulunan: {empCount1}");
            Assert.True(subEmpCount1 > 0, "Taşerona bağlı personel bulunamadı.");
            Assert.True(attCount1 > 0, $"Beklenen Attendances > 0, bulunan: {attCount1}");
            Assert.True(advCount1 >= 6, $"Beklenen Advances >= 6, bulunan: {advCount1}");
            Assert.True(taskCount1 > 0, "Görev seed verisi eklenmedi.");

            // İkinci kez çalıştırıldığında kayıtlar çoğalmamalı
            await DataSeeder.SeedAsync(context);

            Assert.Equal(empCount1, await context.Employees.CountAsync());
            Assert.Equal(attCount1, await context.Attendances.CountAsync());
            Assert.Equal(advCount1, await context.Advances.CountAsync());
            Assert.Equal(taskCount1, await context.ProjectTasks.CountAsync());
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }
}
