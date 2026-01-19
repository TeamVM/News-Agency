using NewsApi.Application.Services.Interfaces;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Exceptions;
using NewsApi.Domain.Interfaces;

namespace NewsApi.Application.Services;

public class LockService : ILockService
{
    private readonly IUnitOfWork _unitOfWork;

    public LockService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<NewsLock> AcquireLockAsync(int newsId, int userId, CancellationToken cancellationToken = default)
    {
        var news = await _unitOfWork.News.GetByIdAsync(newsId, cancellationToken);
        if (news == null)
        {
            throw new NotFoundException("News", newsId);
        }

        var existingLock = await _unitOfWork.Locks.GetByNewsIdAsync(newsId, cancellationToken);

        if (existingLock != null)
        {
            if (existingLock.LockedByUserId == userId)
            {
                return existingLock;
            }

            throw new LockConflictException(existingLock.LockedByUser?.Email ?? "Unknown");
        }

        var newLock = new NewsLock
        {
            NewsId = newsId,
            LockedByUserId = userId,
            LockedAt = DateTime.UtcNow
        };

        await _unitOfWork.Locks.AddAsync(newLock, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await _unitOfWork.Locks.GetByNewsIdAsync(newsId, cancellationToken))!;
    }

    public async Task ReleaseLockAsync(int newsId, int userId, CancellationToken cancellationToken = default)
    {
        var news = await _unitOfWork.News.GetByIdAsync(newsId, cancellationToken);
        if (news == null)
        {
            throw new NotFoundException("News", newsId);
        }

        var existingLock = await _unitOfWork.Locks.GetByNewsIdAsync(newsId, cancellationToken);
        if (existingLock == null)
        {
            throw new NotFoundException("Lock", newsId);
        }

        if (existingLock.LockedByUserId != userId)
        {
            throw new ForbiddenException("Lock is held by another user");
        }

        var lockToDelete = await _unitOfWork.Locks.ReadByNewsIdAsync(newsId, cancellationToken);
        await _unitOfWork.Locks.DeleteAsync(lockToDelete!, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
