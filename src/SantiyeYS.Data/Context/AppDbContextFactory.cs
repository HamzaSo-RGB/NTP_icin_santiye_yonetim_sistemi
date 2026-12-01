using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SantiyeYS.Data.Context;

/// <summary>
/// EF Core CLI ve Migration komutları için tasarım zamanı DbContext fabrikası.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        // Tasarım anında LocalDB bağlantı dizesi kullanılır
        optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=SantiyeYS_Db;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;");

        return new AppDbContext(optionsBuilder.Options);
    }
}
