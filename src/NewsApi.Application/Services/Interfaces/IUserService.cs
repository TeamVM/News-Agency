using NewsApi.Domain.Entities;

namespace NewsApi.Application.Services.Interfaces;

public interface IUserService
{
    Task<List<User>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);
}
