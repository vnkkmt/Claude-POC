using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace TaskFlow.Application.Common.Abstractions;

public interface IApplicationDbContext
{
    // One DbSet<T> per entity, added with each feature slice.

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class; // for RowVersion
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
