namespace NewsApi.Domain.Entities;

public class NewsLock
{
    public int Id { get; set; }
    public int NewsId { get; set; }
    public int LockedByUserId { get; set; }
    public DateTime LockedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public News News { get; set; } = null!;
    public User LockedByUser { get; set; } = null!;
}
