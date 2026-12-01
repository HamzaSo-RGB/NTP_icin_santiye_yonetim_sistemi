using System.Linq.Expressions;
using SantiyeYS.Core.Entities.Common;

namespace SantiyeYS.Core.Interfaces;

/// <summary>
/// Tüm veritabanı varlıkları için genel veri erişim sözleşmesi (Generic Repository Interface).
/// </summary>
/// <typeparam name="T">BaseEntity'den türeyen varlık tipi.</typeparam>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>
    /// Kimliğe göre tek bir varlık getirir.
    /// </summary>
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Koşula uyan ilk varlığı getirir.
    /// </summary>
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tüm aktif varlıkları liste olarak getirir.
    /// </summary>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirli bir filtreye uyan varlıkları getirir.
    /// </summary>
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// İlgili ilişkileri (Include) ile birlikte filtreye uyan varlıkları getirir.
    /// </summary>
    Task<IReadOnlyList<T>> GetAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        CancellationToken cancellationToken = default,
        params Expression<Func<T, object>>[] includes);

    /// <summary>
    /// Filtreye göre varlık olup olmadığını kontrol eder.
    /// </summary>
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filtreye göre varlık sayısını döner.
    /// </summary>
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni bir varlık ekler.
    /// </summary>
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Birden fazla varlığı toplu ekler.
    /// </summary>
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut varlığı günceller.
    /// </summary>
    void Update(T entity);

    /// <summary>
    /// Varlığı mantıksal olarak siler (Soft delete: IsDeleted = true).
    /// </summary>
    void Delete(T entity);

    /// <summary>
    /// Varlıkları toplu olarak mantıksal siler.
    /// </summary>
    void DeleteRange(IEnumerable<T> entities);
}
