using FluentAssertions;
using Moq;
using NewsApi.Application.Services;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Exceptions;
using NewsApi.Domain.Interfaces;

namespace NewsApi.UnitTests.Services;

public class NewsServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<INewsRepository> _newsRepositoryMock;
    private readonly Mock<ILockRepository> _lockRepositoryMock;
    private readonly NewsService _sut;

    public NewsServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _newsRepositoryMock = new Mock<INewsRepository>();
        _lockRepositoryMock = new Mock<ILockRepository>();

        _unitOfWorkMock.Setup(u => u.News).Returns(_newsRepositoryMock.Object);
        _unitOfWorkMock.Setup(u => u.Locks).Returns(_lockRepositoryMock.Object);

        _sut = new NewsService(_unitOfWorkMock.Object);
    }

    #region GetAllNewsAsync

    [Fact]
    public async Task GetAllNewsAsync_ReturnsAllNews()
    {
        // Arrange
        var expectedNews = new List<News>
        {
            new() { Id = 1, Title = "News 1", Text = "Text 1" },
            new() { Id = 2, Title = "News 2", Text = "Text 2" }
        };
        _newsRepositoryMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedNews);

        // Act
        var result = await _sut.GetAllNewsAsync();

        // Assert
        result.Should().BeEquivalentTo(expectedNews);
        _newsRepositoryMock.Verify(r => r.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllNewsAsync_WhenNoNews_ReturnsEmptyList()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<News>());

        // Act
        var result = await _sut.GetAllNewsAsync();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetNewsByIdAsync

    [Fact]
    public async Task GetNewsByIdAsync_WhenNewsExists_ReturnsNews()
    {
        // Arrange
        var expectedNews = new News { Id = 1, Title = "Test", Text = "Text" };
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedNews);

        // Act
        var result = await _sut.GetNewsByIdAsync(1);

        // Assert
        result.Should().BeEquivalentTo(expectedNews);
    }

    [Fact]
    public async Task GetNewsByIdAsync_WhenNewsDoesNotExist_ReturnsNull()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((News?)null);

        // Act
        var result = await _sut.GetNewsByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateNewsAsync

    [Fact]
    public async Task CreateNewsAsync_CreatesAndReturnsNews()
    {
        // Arrange
        var userId = 1;
        var title = "New Title";
        var text = "New Text";
        var createdNews = new News
        {
            Id = 1,
            Title = title,
            Text = text,
            CreatedByUserId = userId,
            UpdatedByUserId = userId
        };

        _newsRepositoryMock.Setup(r => r.AddAsync(It.IsAny<News>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((News n, CancellationToken _) => n);
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdNews);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _sut.CreateNewsAsync(title, text, userId);

        // Assert
        result.Title.Should().Be(title);
        result.Text.Should().Be(text);
        result.CreatedByUserId.Should().Be(userId);
        result.UpdatedByUserId.Should().Be(userId);

        _newsRepositoryMock.Verify(r => r.AddAsync(It.Is<News>(n =>
            n.Title == title &&
            n.Text == text &&
            n.CreatedByUserId == userId &&
            n.UpdatedByUserId == userId), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region UpdateNewsAsync

    [Fact]
    public async Task UpdateNewsAsync_WhenNewsNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((News?)null);

        // Act
        var act = () => _sut.UpdateNewsAsync(999, "Title", "Text", 1);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*News*999*");
    }

    [Fact]
    public async Task UpdateNewsAsync_WhenUserDoesNotOwnLock_ThrowsForbiddenException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Old", Text = "Old" };
        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock?)null);

        // Act
        var act = () => _sut.UpdateNewsAsync(1, "Title", "Text", 1);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*lock*");
    }

    [Fact]
    public async Task UpdateNewsAsync_WhenLockedByAnotherUser_ThrowsLockConflictException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Old", Text = "Old" };
        var otherUserLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 2,
            LockedByUser = new User { Id = 2, Email = "other@test.com" }
        };

        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(otherUserLock);

        // Act
        var act = () => _sut.UpdateNewsAsync(1, "Title", "Text", 1);

        // Assert
        await act.Should().ThrowAsync<LockConflictException>();
    }

    [Fact]
    public async Task UpdateNewsAsync_WhenUserOwnsLock_UpdatesNews()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Old", Text = "Old" };
        var updatedNews = new News
        {
            Id = 1,
            Title = "New Title",
            Text = "New Text",
            UpdatedByUserId = 1
        };

        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedNews);

        // Act
        var result = await _sut.UpdateNewsAsync(1, "New Title", "New Text", 1);

        // Assert
        result.Title.Should().Be("New Title");
        result.Text.Should().Be("New Text");
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region DeleteNewsAsync

    [Fact]
    public async Task DeleteNewsAsync_WhenNewsNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((News?)null);

        // Act
        var act = () => _sut.DeleteNewsAsync(999, 1);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task DeleteNewsAsync_WhenUserDoesNotOwnLock_ThrowsForbiddenException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Test" };
        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock?)null);

        // Act
        var act = () => _sut.DeleteNewsAsync(1, 1);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task DeleteNewsAsync_WhenLockedByAnotherUser_ThrowsLockConflictException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Test" };
        var otherUserLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 2,
            LockedByUser = new User { Id = 2, Email = "other@test.com" }
        };

        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(otherUserLock);

        // Act
        var act = () => _sut.DeleteNewsAsync(1, 1);

        // Assert
        await act.Should().ThrowAsync<LockConflictException>();
    }

    [Fact]
    public async Task DeleteNewsAsync_WhenUserOwnsLock_DeletesNews()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Test" };
        _newsRepositoryMock.Setup(r => r.ReadByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.ExistsForNewsAsync(1, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _sut.DeleteNewsAsync(1, 1);

        // Assert
        _newsRepositoryMock.Verify(r => r.DeleteAsync(news, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
