using NewsApi.Domain.Entities;

namespace NewsApi.Application.Services.Interfaces;

public interface INewsService
{
    Task<List<News>> GetAllNewsAsync(CancellationToken cancellationToken = default);
    Task<News?> GetNewsByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<News> CreateNewsAsync(string title, string text, int userId, CancellationToken cancellationToken = default);
    Task<News> UpdateNewsAsync(int id, string title, string text, int userId, CancellationToken cancellationToken = default);
    Task DeleteNewsAsync(int id, int userId, CancellationToken cancellationToken = default);
}
