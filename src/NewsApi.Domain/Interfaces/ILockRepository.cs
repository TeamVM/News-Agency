using NewsApi.Domain.Entities;

namespace NewsApi.Domain.Interfaces;

public interface ILockRepository
{
    Task<NewsLock?> GetByNewsIdAsync(int newsId, CancellationToken cancellationToken = default);
    Task<NewsLock?> ReadByNewsIdAsync(int newsId, CancellationToken cancellationToken = default);
    Task<NewsLock> AddAsync(NewsLock newsLock, CancellationToken cancellationToken = default);
    Task DeleteAsync(NewsLock newsLock, CancellationToken cancellationToken = default);
    Task<bool> ExistsForNewsAsync(int newsId, int userId, CancellationToken cancellationToken = default);
}
