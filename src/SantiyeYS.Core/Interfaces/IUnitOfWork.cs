using SantiyeYS.Core.Entities.Common;

namespace SantiyeYS.Core.Interfaces;

/// <summary>
/// Veritabanı işlemlerini atomik bir iş birimi olarak yöneten sözleşme (Unit of Work).
/// </summary>
public interface IUnitOfWork : IAsyncDisposable, IDisposable
{
    /// <summary>
    /// Verilen entity tipi için generic repository örneği döner.
    /// </summary>
    IRepository<T> Repository<T>() where T : BaseEntity;

    /// <summary>
    /// Değişiklikleri veritabanına kaydeder.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni bir veritabanı işlemi (Transaction) başlatır.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// İşlemi onaylar ve kaydeder.
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Hata durumunda işlemi geri alır.
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
