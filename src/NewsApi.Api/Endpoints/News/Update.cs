using Ardalis.ApiEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Models;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;
using static NewsApi.Api.Endpoints.News.Update;

namespace NewsApi.Api.Endpoints.News;

[AuthorizeUser]
public class Update : EndpointBaseAsync
    .WithRequest<EndpointRequestWrapper>
    .WithActionResult<EndpointResponse>
{
    public record EndpointRequest
    {
        public required string Title { get; set; }
        public required string Text { get; set; }
    }

    public record EndpointRequestWrapper
    {
        [FromRoute]
        public int Id { get; set; }

        [FromBody]
        public required EndpointRequest Body { get; set; }
    }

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

    public class EndpointRequestValidator : AbstractValidator<EndpointRequest>
    {
        public EndpointRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required")
                .MaximumLength(100).WithMessage("Title cannot exceed 100 characters");

            RuleFor(x => x.Text)
                .NotEmpty().WithMessage("Text is required")
                .MaximumLength(1000).WithMessage("Text cannot exceed 1000 characters");
        }
    }

    private readonly INewsService _newsService;

    public Update(INewsService newsService)
    {
        _newsService = newsService;
    }

    [HttpPut("/api/news/{id}")]
    [AuthorizeUser]
    public override async Task<ActionResult<EndpointResponse>> HandleAsync(
        EndpointRequestWrapper request,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.CurrentUser();

        var news = await _newsService.UpdateNewsAsync(
            request.Id,
            request.Body.Title,
            request.Body.Text,
            user.Id,
            cancellationToken);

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
