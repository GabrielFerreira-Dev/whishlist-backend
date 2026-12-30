using Knowletter.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Knowletter.Api.Controllers;

public sealed record MoneyContributionRequest(string Name, string? Message, decimal Amount);
public sealed record PurchaseRequest(Guid OptionId, string Name, string? Message);

[AllowAnonymous]
[Route("api/public/events/{shareToken}")]
public sealed class PublicController(PublicEventService events) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PublicEventView>> Get(string shareToken, CancellationToken ct) =>
        FromResult(await events.GetAsync(shareToken, ct));

    [EnableRateLimiting("contribute"), HttpPost("categories/{categoryId:guid}/contributions")]
    public async Task<ActionResult<ContributionReceipt>> Contribute(string shareToken, Guid categoryId, MoneyContributionRequest r, CancellationToken ct) =>
        FromResult(await events.ContributeAsync(shareToken, categoryId, r.Name, r.Message, r.Amount, ct));

    [EnableRateLimiting("contribute"), HttpPost("categories/{categoryId:guid}/purchases")]
    public async Task<ActionResult<ContributionReceipt>> Purchase(string shareToken, Guid categoryId, PurchaseRequest r, CancellationToken ct) =>
        FromResult(await events.PurchaseAsync(shareToken, categoryId, r.OptionId, r.Name, r.Message, ct));
}
