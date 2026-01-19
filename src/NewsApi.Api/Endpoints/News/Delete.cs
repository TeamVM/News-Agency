using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Models;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;

namespace NewsApi.Api.Endpoints.News;

[AuthorizeUser]
public class Delete : EndpointBaseAsync
    .WithRequest<int>
    .WithActionResult
{
    private readonly INewsService _newsService;

    public Delete(INewsService newsService)
    {
        _newsService = newsService;
    }

    [HttpDelete("/api/news/{id}")]
    public override async Task<ActionResult> HandleAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.CurrentUser();

        await _newsService.DeleteNewsAsync(id, user.Id, cancellationToken);

        return NoContent();
    }
}
