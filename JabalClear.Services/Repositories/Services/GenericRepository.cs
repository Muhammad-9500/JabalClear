using JabalClear.Data.EF;
using JabalClear.Services.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;



namespace JabalClear.Services.Repositories.Services
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        private readonly AppDbContext _context;
        private readonly DbSet<T> _db;

        public GenericRepository(AppDbContext context)
        {
            _context = context;
            _db = _context.Set<T>();
        }

        public IQueryable<T> Query() => _db.AsQueryable();
        public IQueryable<T> QueryNoTracking() => _db.AsNoTracking();

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        {
            return await _db.AsNoTracking().AnyAsync(predicate);
        }

        // ---------- CREATE ----------
        public async Task<T> AddAsync(T entity)
        {
            await _db.AddAsync(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task AddRangeAsync(IEnumerable<T> entities)
        {
            await _db.AddRangeAsync(entities);
            await _context.SaveChangesAsync();
        }

        // ---------- READ (legacy signatures kept) ----------
        // Your original signature (int id). Kept for compatibility:
        public async Task<T?> GetByIdAsync(int id) => await _db.FindAsync(id);

        // New: work with ANY key type or composite keys
        public async Task<T?> GetByKeysAsync(object[] keys)
            => await _db.FindAsync(keys);

        // New: no-tracking switch for performance
        public async Task<IEnumerable<T>> GetAllAsync(bool asNoTracking = true)
        {
            var q = asNoTracking ? _db.AsNoTracking() : _db.AsQueryable();
            return await q.ToListAsync();
        }

        // Overload to keep your old signature working
        public async Task<IEnumerable<T>> GetAllAsync()
            => await _db.AsNoTracking().ToListAsync();

        // New: filter/paging helpers
        public async Task<List<T>> ListAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            int? skip = null, int? take = null,
            bool asNoTracking = true)
        {
            IQueryable<T> q = _db;
            if (asNoTracking) q = q.AsNoTracking();
            if (predicate != null) q = q.Where(predicate);
            if (orderBy != null) q = orderBy(q);
            if (skip.HasValue) q = q.Skip(skip.Value);
            if (take.HasValue) q = q.Take(take.Value);
            return await q.ToListAsync();
        }

        public async Task<T?> FirstOrDefaultAsync(
            Expression<Func<T, bool>> predicate,
            bool asNoTracking = true)
        {
            var q = asNoTracking ? _db.AsNoTracking() : _db.AsQueryable();
            return await q.FirstOrDefaultAsync(predicate);
        }

        public async Task<bool> ExistsAsync(
            Expression<Func<T, bool>> predicate)
            => await _db.AsNoTracking().AnyAsync(predicate);

        // ---------- UPDATE ----------
        public async Task<T> UpdateAsync(T entity)
        {
            // If detached, attach and mark modified
            var entry = _context.Entry(entity);
            if (entry.State == EntityState.Detached)
            {
                _db.Attach(entity);
                entry.State = EntityState.Modified;
            }

            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task UpdateRangeAsync(IEnumerable<T> entities)
        {
            foreach (var e in entities)
            {
                var entry = _context.Entry(e);
                if (entry.State == EntityState.Detached)
                {
                    _db.Attach(e);
                    entry.State = EntityState.Modified;
                }
            }
            await _context.SaveChangesAsync();
        }

        // ---------- DELETE ----------
        // Keep your original signature
        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _db.FindAsync(id);
            if (entity == null) return false;
            _db.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        // New: delete by arbitrary keys
        public async Task<bool> DeleteByKeysAsync(object[] keys)
        {
            var entity = await _db.FindAsync(keys);
            if (entity == null) return false;
            _db.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        => await _context.Database.BeginTransactionAsync();

    }
}
