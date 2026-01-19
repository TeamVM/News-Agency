using Microsoft.EntityFrameworkCore;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Interfaces;

namespace NewsApi.Infrastructure.Persistence.Repositories;

public class LockRepository : ILockRepository
{
    private readonly AppDbContext _context;

    public LockRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<NewsLock?> GetByNewsIdAsync(int newsId, CancellationToken cancellationToken = default)
    {
        return await _context.NewsLocks
            .AsNoTracking()
            .Include(l => l.LockedByUser)
            .Include(l => l.News)
            .FirstOrDefaultAsync(l => l.NewsId == newsId, cancellationToken);
    }

    public async Task<NewsLock?> ReadByNewsIdAsync(int newsId, CancellationToken cancellationToken = default)
    {
        return await _context.NewsLocks
            .FirstOrDefaultAsync(l => l.NewsId == newsId, cancellationToken);
    }

    public Task<NewsLock> AddAsync(NewsLock newsLock, CancellationToken cancellationToken = default)
    {
        _context.NewsLocks.Add(newsLock);
        return Task.FromResult(newsLock);
    }

    public Task DeleteAsync(NewsLock newsLock, CancellationToken cancellationToken = default)
    {
        _context.NewsLocks.Remove(newsLock);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsForNewsAsync(int newsId, int userId, CancellationToken cancellationToken = default)
    {
        return await _context.NewsLocks
            .AnyAsync(l => l.NewsId == newsId && l.LockedByUserId == userId, cancellationToken);
    }
}
