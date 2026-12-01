using DartForge.EF.DAL;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DartForge.Api.Infrastructure
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly DFDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new();
        private bool _disposed;

        public UnitOfWork(DFDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc/>
        public IRepository<TEntity> Repository<TEntity>() where TEntity : class, new()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var entityType = typeof(TEntity);
            if (_repositories.TryGetValue(entityType, out var existing))
            {
                return (IRepository<TEntity>)existing;
            }

            var repository = new Repository<TEntity>(_context);
            _repositories[entityType] = repository;
            return repository;
        }

        /// <inheritdoc/>
        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            using var activity = RepositoryActivitySource.Instance.StartActivity(
                "UnitOfWork.SaveChangesAsync",
                ActivityKind.Internal);

            try
            {
                var affectedRows = await _context.SaveChangesAsync(cancellationToken);
                activity?.SetTag("db.affected_rows", affectedRows);
                return affectedRows;
            }
            catch (Exception ex)
            {
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                activity?.AddException(ex);
                throw;
            }
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return ValueTask.CompletedTask;
            }

            _disposed = true;
            _repositories.Clear();
            return ValueTask.CompletedTask;
        }
    }
}
