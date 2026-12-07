using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace JabalClear.Services.Repositories.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        IQueryable<T> Query();
        IQueryable<T> QueryNoTracking();
        Task<T> AddAsync(T entity);
        Task AddRangeAsync(IEnumerable<T> entities);
        Task<T?> GetByIdAsync(int id);

        // New: works for any PK or composite keys
        Task<T?> GetByKeysAsync(object[] keys);
        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);


        // All records
        Task<IEnumerable<T>> GetAllAsync(bool asNoTracking = true);

        // Overload to keep compatibility with your current code
        Task<IEnumerable<T>> GetAllAsync();

        // Flexible query
        Task<List<T>> ListAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            int? skip = null, int? take = null,
            bool asNoTracking = true);

        Task<T?> FirstOrDefaultAsync(
            Expression<Func<T, bool>> predicate,
            bool asNoTracking = true);

        Task<bool> ExistsAsync(
            Expression<Func<T, bool>> predicate);

        // ---------- UPDATE ----------
        Task<T> UpdateAsync(T entity);
        Task UpdateRangeAsync(IEnumerable<T> entities);

        // ---------- DELETE ----------
        Task<bool> DeleteAsync(int id);
        Task<bool> DeleteByKeysAsync(object[] keys);

        Task<IDbContextTransaction> BeginTransactionAsync();
    }
}
