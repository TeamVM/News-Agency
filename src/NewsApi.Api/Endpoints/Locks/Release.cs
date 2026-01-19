using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Models;
using NewsApi.Api.Filters;
using NewsApi.Application.Services.Interfaces;
using Swashbuckle.AspNetCore.Annotations;

namespace NewsApi.Api.Endpoints.Locks;

public class Release : EndpointBaseAsync
    .WithRequest<int>
    .WithActionResult
{
    private readonly ILockService _lockService;

    public Release(ILockService lockService)
    {
        _lockService = lockService;
    }

    [HttpDelete("/api/news/{id}/lock")]
    [AuthorizeUser]
    public override async Task<ActionResult> HandleAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.CurrentUser();

        await _lockService.ReleaseLockAsync(
            id,
            user.Id,
            cancellationToken);

        return NoContent();
    }
}
