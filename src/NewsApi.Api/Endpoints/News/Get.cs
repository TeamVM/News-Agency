using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Models;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;
using static NewsApi.Api.Endpoints.News.Get;

namespace NewsApi.Api.Endpoints.News;

public class Get : EndpointBaseAsync
    .WithRequest<int>
    .WithActionResult<EndpointResponse>
{
    public record EndpointResponse
    {
        public int Id { get; set; }
        public required string Title { get; set; }
        public required string Text { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
        public LockInfo? Lock { get; set; }
    }

    public record LockInfo
    {
        public required string LockedBy { get; set; }
        public DateTime LockedAt { get; set; }
    }

    private readonly INewsService _newsService;

    public Get(INewsService newsService)
    {
        _newsService = newsService;
    }

    [HttpGet("/api/news/{id}", Name = "News.Get")]
    [AuthorizeUser]
    public override async Task<ActionResult<EndpointResponse>> HandleAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var news = await _newsService.GetNewsByIdAsync(id, cancellationToken);

        if (news == null)
        {
            return NotFound(new ErrorResponse { Error = "News not found" });
        }

        var response = new EndpointResponse
        {
            Id = news.Id,
            Title = news.Title,
            Text = news.Text,
            CreatedAt = news.CreatedAt,
            UpdatedAt = news.UpdatedAt,
            CreatedBy = news.CreatedByUser?.Email,
            UpdatedBy = news.UpdatedByUser?.Email,
            Lock = news.Lock != null ? new LockInfo
            {
                LockedBy = news.Lock.LockedByUser?.Email ?? "Unknown",
                LockedAt = news.Lock.LockedAt
            } : null
        };

        return Ok(response);
    }
}
