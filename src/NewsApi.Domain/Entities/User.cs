namespace NewsApi.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<News> CreatedNews { get; set; } = new List<News>();
    public ICollection<News> UpdatedNews { get; set; } = new List<News>();
    public ICollection<NewsLock> Locks { get; set; } = new List<NewsLock>();
}
