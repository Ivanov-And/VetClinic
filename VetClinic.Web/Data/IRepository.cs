using System.Linq.Expressions;
using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public interface IRepository<T> where T : class, IEntity
{
    Task<List<T>> GetAllAsync(params Expression<Func<T, object?>>[] include);
    Task<T?> GetByIdAsync(int id);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
}
