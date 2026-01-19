using Microsoft.Extensions.DependencyInjection;
using NewsApi.Application.Services;
using NewsApi.Application.Services.Interfaces;

namespace NewsApi.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<INewsService, NewsService>();
        services.AddScoped<ILockService, LockService>();

        return services;
    }
}
