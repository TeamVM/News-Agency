using FluentAssertions;
using Moq;
using NewsApi.Application.Services;
using NewsApi.Domain.Entities;
using NewsApi.Domain.Exceptions;
using NewsApi.Domain.Interfaces;

namespace NewsApi.UnitTests.Services;

public class LockServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<INewsRepository> _newsRepositoryMock;
    private readonly Mock<ILockRepository> _lockRepositoryMock;
    private readonly LockService _sut;

    public LockServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _newsRepositoryMock = new Mock<INewsRepository>();
        _lockRepositoryMock = new Mock<ILockRepository>();

        _unitOfWorkMock.Setup(u => u.News).Returns(_newsRepositoryMock.Object);
        _unitOfWorkMock.Setup(u => u.Locks).Returns(_lockRepositoryMock.Object);

        _sut = new LockService(_unitOfWorkMock.Object);
    }

    #region AcquireLockAsync

    [Fact]
    public async Task AcquireLockAsync_WhenNewsNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((News?)null);

        // Act
        var act = () => _sut.AcquireLockAsync(999, 1);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*News*999*");
    }

    [Fact]
    public async Task AcquireLockAsync_WhenNoExistingLock_CreatesNewLock()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        var user = new User { Id = 1, Email = "test@test.com" };
        var expectedLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 1,
            LockedByUser = user
        };

        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock?)null);
        _lockRepositoryMock.Setup(r => r.AddAsync(It.IsAny<NewsLock>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock l, CancellationToken _) => l);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // After save, return the lock with navigation properties
        _lockRepositoryMock.SetupSequence(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock?)null)
            .ReturnsAsync(expectedLock);

        // Act
        var result = await _sut.AcquireLockAsync(1, 1);

        // Assert
        result.NewsId.Should().Be(1);
        result.LockedByUserId.Should().Be(1);

        _lockRepositoryMock.Verify(r => r.AddAsync(It.Is<NewsLock>(l =>
            l.NewsId == 1 && l.LockedByUserId == 1), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AcquireLockAsync_WhenUserAlreadyOwnsLock_ReturnsSameLock()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        var existingLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 1,
            LockedByUser = new User { Id = 1, Email = "test@test.com" }
        };

        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLock);

        // Act
        var result = await _sut.AcquireLockAsync(1, 1);

        // Assert
        result.Should().Be(existingLock);
        _lockRepositoryMock.Verify(r => r.AddAsync(It.IsAny<NewsLock>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AcquireLockAsync_WhenLockedByAnotherUser_ThrowsLockConflictException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        var existingLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 2,
            LockedByUser = new User { Id = 2, Email = "other@test.com" }
        };

        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLock);

        // Act
        var act = () => _sut.AcquireLockAsync(1, 1);

        // Assert
        var exception = await act.Should().ThrowAsync<LockConflictException>();
        exception.Which.LockedBy.Should().Be("other@test.com");
    }

    #endregion

    #region ReleaseLockAsync

    [Fact]
    public async Task ReleaseLockAsync_WhenNewsNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((News?)null);

        // Act
        var act = () => _sut.ReleaseLockAsync(999, 1);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*News*999*");
    }

    [Fact]
    public async Task ReleaseLockAsync_WhenLockNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NewsLock?)null);

        // Act
        var act = () => _sut.ReleaseLockAsync(1, 1);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Lock*1*");
    }

    [Fact]
    public async Task ReleaseLockAsync_WhenLockedByAnotherUser_ThrowsForbiddenException()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        var existingLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 2,
            LockedByUser = new User { Id = 2, Email = "other@test.com" }
        };

        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLock);

        // Act
        var act = () => _sut.ReleaseLockAsync(1, 1);

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*another user*");
    }

    [Fact]
    public async Task ReleaseLockAsync_WhenUserOwnsLock_DeletesLock()
    {
        // Arrange
        var news = new News { Id = 1, Title = "Test", Text = "Text" };
        var existingLock = new NewsLock
        {
            Id = 1,
            NewsId = 1,
            LockedByUserId = 1,
            LockedByUser = new User { Id = 1, Email = "test@test.com" }
        };
        var trackedLock = new NewsLock { Id = 1, NewsId = 1, LockedByUserId = 1 };

        _newsRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(news);
        _lockRepositoryMock.Setup(r => r.GetByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingLock);
        _lockRepositoryMock.Setup(r => r.ReadByNewsIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trackedLock);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        await _sut.ReleaseLockAsync(1, 1);

        // Assert
        _lockRepositoryMock.Verify(r => r.DeleteAsync(trackedLock, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
