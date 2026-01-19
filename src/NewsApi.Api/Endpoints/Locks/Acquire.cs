using Ardalis.ApiEndpoints;
using Microsoft.AspNetCore.Mvc;
using NewsApi.Api.Filters;
using NewsApi.Api.Models;
using NewsApi.Application.Services.Interfaces;
using static NewsApi.Api.Endpoints.Locks.Acquire;

namespace NewsApi.Api.Endpoints.Locks;

public class Acquire : EndpointBaseAsync
    .WithRequest<int>
    .WithActionResult<EndpointResponse>
{
    public record EndpointResponse
    {
        public int NewsId { get; set; }
        public required string LockedBy { get; set; }
        public DateTime LockedAt { get; set; }
    }

    private readonly ILockService _lockService;

    public Acquire(ILockService lockService)
    {
        _lockService = lockService;
    }

    [HttpPost("/api/news/{id}/lock")]
    [AuthorizeUser]
    public override async Task<ActionResult<EndpointResponse>> HandleAsync(
        [FromRoute] int id,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.CurrentUser();

        var lockEntity = await _lockService.AcquireLockAsync(id, user.Id, cancellationToken);

        var response = new EndpointResponse
        {
            NewsId = lockEntity.NewsId,
            LockedBy = lockEntity.LockedByUser?.Email ?? "Unknown",
            LockedAt = lockEntity.LockedAt
        };

        return Ok(response);
    }
}
