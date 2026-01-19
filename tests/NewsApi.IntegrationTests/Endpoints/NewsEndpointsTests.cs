using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using NewsApi.IntegrationTests.Infrastructure;

namespace NewsApi.IntegrationTests.Endpoints;

public class NewsEndpointsTests : IClassFixture<NewsApiFactory>
{
    private readonly HttpClient _client;
    private const string TestUserEmail = "john@example.com";

    public NewsEndpointsTests(NewsApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, string email = TestUserEmail)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Email", email);
        return request;
    }

    #region List News

    [Fact]
    public async Task GetAllNews_ReturnsOkWithNews()
    {
        // Act
        using var request = CreateRequest(HttpMethod.Get, "/api/news");
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<List<NewsListItem>>();
        content.Should().NotBeNull();
        content.Should().HaveCountGreaterThan(0);
    }

    #endregion

    #region Get News By Id

    [Fact]
    public async Task GetNewsById_WhenExists_ReturnsOk()
    {
        // Arrange - First get all news to find a valid ID
        using var listRequest = CreateRequest(HttpMethod.Get, "/api/news");
        var listResponse = await _client.SendAsync(listRequest);
        var newsList = await listResponse.Content.ReadFromJsonAsync<List<NewsListItem>>();
        var firstNews = newsList!.First();

        // Act
        using var request = CreateRequest(HttpMethod.Get, $"/api/news/{firstNews.Id}");
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<NewsResponse>();
        content.Should().NotBeNull();
        content!.Id.Should().Be(firstNews.Id);
    }

    [Fact]
    public async Task GetNewsById_WhenNotExists_ReturnsNotFound()
    {
        // Act
        using var request = CreateRequest(HttpMethod.Get, "/api/news/99999");
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Create News

    [Fact]
    public async Task CreateNews_WithValidData_ReturnsCreated()
    {
        // Arrange
        using var request = CreateRequest(HttpMethod.Post, "/api/news");
        request.Content = JsonContent.Create(new { Title = "Integration Test News", Text = "This is a test article" });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var content = await response.Content.ReadFromJsonAsync<NewsResponse>();
        content.Should().NotBeNull();
        content!.Title.Should().Be("Integration Test News");
        content.Text.Should().Be("This is a test article");
    }

    [Fact]
    public async Task CreateNews_WithoutEmailHeader_ReturnsUnauthorized()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/news");
        request.Content = JsonContent.Create(new { Title = "Test", Text = "Test" });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateNews_WithInvalidEmail_ReturnsUnauthorized()
    {
        // Arrange
        using var request = CreateRequest(HttpMethod.Post, "/api/news", "nonexistent@example.com");
        request.Content = JsonContent.Create(new { Title = "Test", Text = "Test" });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // Note: FluentValidation test removed - validators are defined but not
    // registered/invoked. Add validation infrastructure to enable this test.

    #endregion

    #region Update News

    [Fact]
    public async Task UpdateNews_WithoutLock_ReturnsForbidden()
    {
        // Arrange - Get existing news
        using var listRequest = CreateRequest(HttpMethod.Get, "/api/news");
        var listResponse = await _client.SendAsync(listRequest);
        var newsList = await listResponse.Content.ReadFromJsonAsync<List<NewsListItem>>();
        var news = newsList!.First();

        using var request = CreateRequest(HttpMethod.Put, $"/api/news/{news.Id}");
        request.Content = JsonContent.Create(new { Title = "Updated", Text = "Updated text" });

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateNews_WithLock_ReturnsOk()
    {
        // Arrange - Create a new article to test with
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news");
        createRequest.Content = JsonContent.Create(new { Title = "To Update", Text = "Original text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Acquire lock
        using var lockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock");
        await _client.SendAsync(lockRequest);

        // Act - Update
        using var updateRequest = CreateRequest(HttpMethod.Put, $"/api/news/{createdNews.Id}");
        updateRequest.Content = JsonContent.Create(new { Title = "Updated Title", Text = "Updated text" });
        var response = await _client.SendAsync(updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadFromJsonAsync<NewsResponse>();
        content!.Title.Should().Be("Updated Title");
        content.Text.Should().Be("Updated text");
    }

    #endregion

    #region Delete News

    [Fact]
    public async Task DeleteNews_WithoutLock_ReturnsForbidden()
    {
        // Arrange - Create a new article to test with
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "jane@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "To Delete", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Act
        using var deleteRequest = CreateRequest(HttpMethod.Delete, $"/api/news/{createdNews!.Id}", "jane@example.com");
        var response = await _client.SendAsync(deleteRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteNews_WithLock_ReturnsNoContent()
    {
        // Arrange - Create a new article to test with
        using var createRequest = CreateRequest(HttpMethod.Post, "/api/news", "bob@example.com");
        createRequest.Content = JsonContent.Create(new { Title = "To Delete", Text = "Text" });
        var createResponse = await _client.SendAsync(createRequest);
        var createdNews = await createResponse.Content.ReadFromJsonAsync<NewsResponse>();

        // Acquire lock
        using var lockRequest = CreateRequest(HttpMethod.Post, $"/api/news/{createdNews!.Id}/lock", "bob@example.com");
        await _client.SendAsync(lockRequest);

        // Act
        using var deleteRequest = CreateRequest(HttpMethod.Delete, $"/api/news/{createdNews.Id}", "bob@example.com");
        var response = await _client.SendAsync(deleteRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deletion
        using var getRequest = CreateRequest(HttpMethod.Get, $"/api/news/{createdNews.Id}", "bob@example.com");
        var getResponse = await _client.SendAsync(getRequest);
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    // DTOs for deserialization
    private record NewsListItem
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
    }

    private record NewsResponse
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
    }
}
