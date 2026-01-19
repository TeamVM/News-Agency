using NewsApi.Domain.Entities;

namespace NewsApi.Infrastructure.Persistence;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        // Check if already seeded
        if (context.Users.Any())
        {
            return;
        }

        // Seed users
        var users = new List<User>
        {
            new User { Email = "john@example.com", DisplayName = "John Editor" },
            new User { Email = "jane@example.com", DisplayName = "Jane Writer" },
            new User { Email = "bob@example.com", DisplayName = "Bob Reader" },
            new User { Email = "alice@example.com", DisplayName = "Alice Admin" },
            new User { Email = "charlie@example.com", DisplayName = "Charlie News" }
        };

        context.Users.AddRange(users);
        context.SaveChanges();

        // Seed news articles
        var john = context.Users.First(u => u.Email == "john@example.com");
        var jane = context.Users.First(u => u.Email == "jane@example.com");

        var newsArticles = new List<News>
        {
            new News
            {
                Title = "Welcome to Our News Platform",
                Text = "This is the first news article on our platform. Stay tuned for more updates and breaking news from around the world.",
                CreatedByUserId = john.Id,
                UpdatedByUserId = john.Id
            },
            new News
            {
                Title = "Technology Trends 2024",
                Text = "Artificial Intelligence continues to reshape industries. From healthcare to finance, AI-powered solutions are becoming mainstream.",
                CreatedByUserId = jane.Id,
                UpdatedByUserId = jane.Id
            },
            new News
            {
                Title = "Local Community Event",
                Text = "The annual community festival will be held next weekend. Join us for food, music, and family-friendly activities.",
                CreatedByUserId = john.Id,
                UpdatedByUserId = jane.Id
            }
        };

        context.News.AddRange(newsArticles);
        context.SaveChanges();
    }
}
