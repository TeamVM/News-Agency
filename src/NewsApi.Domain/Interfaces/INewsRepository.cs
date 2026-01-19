using NewsApi.Domain.Entities;

namespace NewsApi.Domain.Interfaces;

public interface INewsRepository
{
    Task<List<News>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<News?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<News?> ReadByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<News> AddAsync(News news, CancellationToken cancellationToken = default);
    Task UpdateAsync(News news, CancellationToken cancellationToken = default);
    Task DeleteAsync(News news, CancellationToken cancellationToken = default);
}
