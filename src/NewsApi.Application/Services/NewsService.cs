using NewsApi.Application.Services.Interfaces;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Exceptions;
using NewsApi.Domain.Interfaces;

namespace NewsApi.Application.Services;

public class NewsService : INewsService
{
    private readonly IUnitOfWork _unitOfWork;

    public NewsService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<News>> GetAllNewsAsync(CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.News.GetAllAsync(cancellationToken);
    }

    public async Task<News?> GetNewsByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.News.GetByIdAsync(id, cancellationToken);
    }

    public async Task<News> CreateNewsAsync(string title, string text, int userId, CancellationToken cancellationToken = default)
    {
        var news = new News
        {
            Title = title,
            Text = text,
            CreatedByUserId = userId,
            UpdatedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _unitOfWork.News.AddAsync(news, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await _unitOfWork.News.GetByIdAsync(news.Id, cancellationToken))!;
    }

    public async Task<News> UpdateNewsAsync(int id, string title, string text, int userId, CancellationToken cancellationToken = default)
    {
        var news = await _unitOfWork.News.ReadByIdAsync(id, cancellationToken);
        if (news == null)
        {
            throw new NotFoundException("News", id);
        }

        var ownsLock = await _unitOfWork.Locks.ExistsForNewsAsync(id, userId, cancellationToken);
        if (!ownsLock)
        {
            var currentLock = await _unitOfWork.Locks.GetByNewsIdAsync(id, cancellationToken);
            if (currentLock != null)
            {
                throw new LockConflictException(currentLock.LockedByUser?.Email ?? "Unknown");
            }
            throw new ForbiddenException("You must acquire a lock before updating this news article");
        }

        news.Title = title;
        news.Text = text;
        news.UpdatedByUserId = userId;
        news.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await _unitOfWork.News.GetByIdAsync(id, cancellationToken))!;
    }

    public async Task DeleteNewsAsync(int id, int userId, CancellationToken cancellationToken = default)
    {
        var news = await _unitOfWork.News.ReadByIdAsync(id, cancellationToken);
        if (news == null)
        {
            throw new NotFoundException("News", id);
        }

        var ownsLock = await _unitOfWork.Locks.ExistsForNewsAsync(id, userId, cancellationToken);
        if (!ownsLock)
        {
            var currentLock = await _unitOfWork.Locks.GetByNewsIdAsync(id, cancellationToken);
            if (currentLock != null)
            {
                throw new LockConflictException(currentLock.LockedByUser?.Email ?? "Unknown");
            }
            throw new ForbiddenException("You must acquire a lock before deleting this news article");
        }

        await _unitOfWork.News.DeleteAsync(news, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
