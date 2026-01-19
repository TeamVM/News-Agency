using Ardalis.ApiEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using static NewsApi.Api.Endpoints.News.Create;

namespace NewsApi.Api.Endpoints.News;

public class Create : EndpointBaseAsync
    .WithRequest<EndpointRequest>
    .WithActionResult<EndpointResponse>
{
    public record EndpointRequest
    {
        public required string Title { get; set; }
        public required string Text { get; set; }
    }

    public record EndpointResponse
    {
        public required int Id { get; set; }
        public required string Title { get; set; }
        public required string Text { get; set; }
        public required DateTime CreatedAt { get; set; }
        public required DateTime UpdatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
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

    public Create(INewsService newsService)
    {
        _newsService = newsService;
    }

    [HttpPost("/api/news")]
    [AuthorizeUser]
    public override async Task<ActionResult<EndpointResponse>> HandleAsync(
        [FromBody] EndpointRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.CurrentUser();

        var news = await _newsService.CreateNewsAsync(
            request.Title,
            request.Text,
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
            UpdatedBy = news.UpdatedByUser?.Email
        };

        return CreatedAtRoute("News.Get", new { id = news.Id }, response);
    }
}
