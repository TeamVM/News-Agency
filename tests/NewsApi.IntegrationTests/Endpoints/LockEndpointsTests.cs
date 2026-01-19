using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using NewsApi.IntegrationTests.Infrastructure;

namespace NewsApi.IntegrationTests.Endpoints;

public class LockEndpointsTests : IClassFixture<NewsApiFactory>
{
    private readonly HttpClient _client;
    private const string TestUserEmail = "alice@example.com";

    public LockEndpointsTests(NewsApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, string email = TestUserEmail)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Email", email);
        return request;
    }

    #region Acquire Lock

    [Fact]
    public async Task AcquireLock_WhenNewsExists_ReturnsOk()
    {
        // Arrange - Create a new article
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news");
        createRequest.Content = JsonContent.Create(new { Title = "Lock Test Article", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Act
        using var lockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock");
        var response = await _client.SendAsync(lockRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<LockResponse>();
        content.Should().NotBeNull();
        content!.NewsId.Should().Be(createdNews.Id);
        content.LockedBy.Should().Be(TestUserEmail);
    }

    [Fact]
    public async Task AcquireLock_WhenNewsNotFound_ReturnsNotFound()
    {
        // Arrange
        using var request = CreateRequest(HttpMethod.Post, "/api/news/99999/lock");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AcquireLock_WithoutEmailHeader_ReturnsUnauthorized()
    {
        // Act
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/news/1/lock");
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AcquireLock_WhenAlreadyOwned_ReturnsSameLock()
    {
        // Arrange - Create article and acquire lock
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "charlie@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "Double Lock Test", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // First lock
        using var firstLockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock", "charlie@example.com");
        var firstLockResponse = await _client.SendAsync(firstLockRequest);
        var firstLock = await firstLockResponse.Content.ReadFromJsonAsync<LockResponse>();

        // Act - Try to acquire again
        using var secondLockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews.Id}/lock", "charlie@example.com");
        var response = await _client.SendAsync(secondLockRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var secondLock = await response.Content.ReadFromJsonAsync<LockResponse>();
        secondLock!.LockedAt.Should().Be(firstLock!.LockedAt);
    }

    [Fact]
    public async Task AcquireLock_WhenLockedByAnother_ReturnsConflict()
    {
        // Arrange - Create article and lock by first user
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "john@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "Conflict Test", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // First user acquires lock
        using var firstLockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock", "john@example.com");
        await _client.SendAsync(firstLockRequest);

        // Act - Second user tries to acquire
        using var secondLockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews.Id}/lock", "jane@example.com");
        var response = await _client.SendAsync(secondLockRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    #endregion

    #region Release Lock

    [Fact]
    public async Task ReleaseLock_WhenOwned_ReturnsNoContent()
    {
        // Arrange - Create article and acquire lock
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "bob@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "Release Test", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Acquire lock
        using var lockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock", "bob@example.com");
        await _client.SendAsync(lockRequest);

        // Act
        using var releaseRequest = CreateRequest(HttpMethod.Delete, $"/api/news/{createdNews.Id}/lock", "bob@example.com");
        var response = await _client.SendAsync(releaseRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReleaseLock_WhenNewsNotFound_ReturnsNotFound()
    {
        // Arrange
        using var request = CreateRequest(HttpMethod.Delete, "/api/news/99999/lock", "bob@example.com");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReleaseLock_WhenNotLocked_ReturnsNotFound()
    {
        // Arrange - Create article without locking
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news");
        createRequest.Content = JsonContent.Create(new { Title = "No Lock Article", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Act
        using var releaseRequest = CreateRequest(HttpMethod.Delete, $"/api/news/{createdNews!.Id}/lock");
        var response = await _client.SendAsync(releaseRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReleaseLock_WhenLockedByAnother_ReturnsForbidden()
    {
        // Arrange - Create article and lock by first user
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "john@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "Others Lock", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // First user acquires lock
        using var lockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock", "john@example.com");
        await _client.SendAsync(lockRequest);

        // Act - Second user tries to release
        using var releaseRequest = CreateRequest(HttpMethod.Delete, $"/api/news/{createdNews.Id}/lock", "jane@example.com");
        var response = await _client.SendAsync(releaseRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ReleaseLock_WithoutEmailHeader_ReturnsUnauthorized()
    {
        // Act
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/news/1/lock");
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    // DTOs for deserialization
    private record NewsResponse
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
    }

    private record LockResponse
    {
        public int NewsId { get; init; }
        public string LockedBy { get; init; } = string.Empty;
        public DateTime LockedAt { get; init; }
    }
}
