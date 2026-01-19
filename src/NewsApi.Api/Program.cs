using Microsoft.EntityFrameworkCore;
using NewsApi.Api.Middleware;
using NewsApi.Application;
using NewsApi.Infrastructure;
using NewsApi.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add controllers and endpoints
builder.Services.AddControllers();

var app = builder.Build();

// Exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapControllers();

// Seed database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();
    DbInitializer.Initialize(context);
}

app.Run();

// Make Program accessible for integration tests
public partial class Program { }
