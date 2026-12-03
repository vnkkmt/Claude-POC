using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Common.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Project> Projects { get; }

    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class; // for RowVersion
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
