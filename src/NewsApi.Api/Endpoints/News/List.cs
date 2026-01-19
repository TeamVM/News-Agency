using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;
using static NewsApi.Api.Endpoints.News.List;

namespace NewsApi.Api.Endpoints.News;

public class List : EndpointBaseAsync
    .WithoutRequest
    .WithActionResult<List<EndpointResponse>>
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

    public List(INewsService newsService)
    {
        _newsService = newsService;
    }

    [HttpGet("/api/news")]
    [AuthorizeUser]
    public override async Task<ActionResult<List<EndpointResponse>>> HandleAsync(
        CancellationToken cancellationToken = default)
    {
        var news = await _newsService.GetAllNewsAsync(cancellationToken);

        var response = news.Select(n => new EndpointResponse
        {
            Id = n.Id,
            Title = n.Title,
            Text = n.Text,
            CreatedAt = n.CreatedAt,
            UpdatedAt = n.UpdatedAt,
            CreatedBy = n.CreatedByUser?.Email,
            UpdatedBy = n.UpdatedByUser?.Email,
            Lock = n.Lock != null ? new LockInfo
            {
                LockedBy = n.Lock.LockedByUser?.Email ?? "Unknown",
                LockedAt = n.Lock.LockedAt
            } : null
        }).ToList();

        return Ok(response);
    }
}
