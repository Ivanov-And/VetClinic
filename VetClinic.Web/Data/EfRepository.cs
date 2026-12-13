using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public class EfRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly AppDbContext _db;

    public EfRepository(AppDbContext db) => _db = db;

    public Task<List<T>> GetAllAsync(params Expression<Func<T, object?>>[] include)
    {
        IQueryable<T> query = _db.Set<T>().AsNoTracking();
        foreach (var path in include) query = query.Include(path);
        return query.ToListAsync();
    }

    public Task<T?> GetByIdAsync(int id) =>
        _db.Set<T>().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

    public async Task AddAsync(T entity)
    {
        _db.Set<T>().Add(entity);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(T entity)
    {
        _db.Set<T>().Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(T entity)
    {
        _db.Set<T>().Remove(entity);
        await _db.SaveChangesAsync();
    }
}
