using NewsApi.Domain.Entities;

namespace NewsApi.Application.Services.Interfaces;

public interface ILockService
{
    Task<NewsLock> AcquireLockAsync(int newsId, int userId, CancellationToken cancellationToken = default);
    Task ReleaseLockAsync(int newsId, int userId, CancellationToken cancellationToken = default);
}
