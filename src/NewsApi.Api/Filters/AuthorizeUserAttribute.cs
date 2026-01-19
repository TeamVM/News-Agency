using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using NewsApi.Api.Models;
using NewsApi.Domain.Entities;
using NewsApi.Infrastructure.Persistence;

namespace NewsApi.Api.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeUserAttribute : Attribute, IAsyncActionFilter
{
    private const string EmailHeader = "Email";
    private const string CurrentUserKey = "CurrentUser";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue(EmailHeader, out var emailValue)
            || string.IsNullOrWhiteSpace(emailValue))
        {
            context.Result = new UnauthorizedObjectResult(new ErrorResponse
            {
                Error = "User identification required",
                Details = "Please provide Email header"
            });
            return;
        }

        var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == emailValue.ToString());

        if (user == null)
        {
            context.Result = new UnauthorizedObjectResult(new ErrorResponse
            {
                Error = "User not found",
                Details = $"No user found with email: {emailValue}"
            });
            return;
        }

        context.HttpContext.Items[CurrentUserKey] = user;
        await next();
    }
}

public static class HttpContextExtensions
{
    private const string CurrentUserKey = "CurrentUser";

    public static User? GetCurrentUser(this HttpContext context)
    {
        return context.Items[CurrentUserKey] as User;
    }

    public static User CurrentUser(this HttpContext context)
    {
        return context.Items[CurrentUserKey] as User
            ?? throw new InvalidOperationException("User not authenticated. Ensure [AuthorizeUser] attribute is applied.");
    }
}
