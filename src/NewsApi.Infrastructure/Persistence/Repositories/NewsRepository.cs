using Microsoft.EntityFrameworkCore;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Interfaces;

namespace NewsApi.Infrastructure.Persistence.Repositories;

public class NewsRepository : INewsRepository
{
    private readonly AppDbContext _context;

    public NewsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<News>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.News
            .AsNoTracking()
            .Include(n => n.CreatedByUser)
            .Include(n => n.UpdatedByUser)
            .Include(n => n.Lock)
                .ThenInclude(l => l!.LockedByUser)
            .OrderByDescending(n => n.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<News?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.News
            .AsNoTracking()
            .Include(n => n.CreatedByUser)
            .Include(n => n.UpdatedByUser)
            .Include(n => n.Lock)
                .ThenInclude(l => l!.LockedByUser)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public async Task<News?> ReadByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.News
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
    }

    public Task<News> AddAsync(News news, CancellationToken cancellationToken = default)
    {
        _context.News.Add(news);
        return Task.FromResult(news);
    }

    public Task UpdateAsync(News news, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task DeleteAsync(News news, CancellationToken cancellationToken = default)
    {
        _context.News.Remove(news);
        return Task.CompletedTask;
    }
}
