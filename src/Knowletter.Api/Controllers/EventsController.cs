using Knowletter.Application.Events;
using Knowletter.Application.Products;
using Knowletter.Domain.Events;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Knowletter.Api.Controllers;

public sealed record CategoryRequest(string Name);
public sealed record PreviewRequest(string Url);

[Route("api/events")]
public sealed class EventsController(EventService events) : ApiControllerBase
{
    private const string Category = "{eventId:guid}/categories/{categoryId:guid}";

    [HttpGet]
    public async Task<ActionResult<List<EventSummary>>> List(CancellationToken ct) =>
        FromResult(await events.ListAsync(UserId, ct));

    [HttpPost]
    public async Task<ActionResult<OwnerEventView>> Create(EventInput input, CancellationToken ct) =>
        FromResult(await events.CreateAsync(UserId, input, ct));

    [HttpGet("{eventId:guid}")]
    public async Task<ActionResult<OwnerEventView>> Get(Guid eventId, CancellationToken ct) =>
        FromResult(await events.GetAsync(UserId, eventId, ct));

    [HttpPut("{eventId:guid}")]
    public async Task<ActionResult<OwnerEventView>> Update(Guid eventId, EventInput input, CancellationToken ct) =>
        FromResult(await events.UpdateAsync(UserId, eventId, input, ct));

    [HttpDelete("{eventId:guid}")]
    public async Task<ActionResult> Delete(Guid eventId, CancellationToken ct) =>
        FromResult(await events.DeleteAsync(UserId, eventId, ct));

    [HttpPost("{eventId:guid}/categories")]
    public async Task<ActionResult<OwnerEventView>> AddCategory(Guid eventId, CategoryRequest r, CancellationToken ct) =>
        FromResult(await events.AddCategoryAsync(UserId, eventId, r.Name, ct));

    [HttpPut(Category)]
    public async Task<ActionResult<OwnerEventView>> RenameCategory(Guid eventId, Guid categoryId, CategoryRequest r, CancellationToken ct) =>
        FromResult(await events.RenameCategoryAsync(UserId, eventId, categoryId, r.Name, ct));

    [HttpDelete(Category)]
    public async Task<ActionResult<OwnerEventView>> RemoveCategory(Guid eventId, Guid categoryId, CancellationToken ct) =>
        FromResult(await events.RemoveCategoryAsync(UserId, eventId, categoryId, ct));

    [HttpPost(Category + "/options")]
    public async Task<ActionResult<OwnerEventView>> AddOption(Guid eventId, Guid categoryId, ProductDetails details, CancellationToken ct) =>
        FromResult(await events.AddOptionAsync(UserId, eventId, categoryId, details, ct));

    [HttpPut(Category + "/options/{optionId:guid}")]
    public async Task<ActionResult<OwnerEventView>> UpdateOption(Guid eventId, Guid categoryId, Guid optionId, ProductDetails details, CancellationToken ct) =>
        FromResult(await events.UpdateOptionAsync(UserId, eventId, categoryId, optionId, details, ct));

    [HttpDelete(Category + "/options/{optionId:guid}")]
    public async Task<ActionResult<OwnerEventView>> RemoveOption(Guid eventId, Guid categoryId, Guid optionId, CancellationToken ct) =>
        FromResult(await events.RemoveOptionAsync(UserId, eventId, categoryId, optionId, ct));

    [HttpPost(Category + "/contributions/{contributionId:guid}/confirm")]
    public async Task<ActionResult<OwnerEventView>> Confirm(Guid eventId, Guid categoryId, Guid contributionId, CancellationToken ct) =>
        FromResult(await events.ConfirmContributionAsync(UserId, eventId, categoryId, contributionId, ct));

    [HttpPost(Category + "/contributions/{contributionId:guid}/cancel")]
    public async Task<ActionResult<OwnerEventView>> Cancel(Guid eventId, Guid categoryId, Guid contributionId, CancellationToken ct) =>
        FromResult(await events.CancelContributionAsync(UserId, eventId, categoryId, contributionId, ct));

    [EnableRateLimiting("preview"), HttpPost("/api/products/preview")]
    public async Task<ActionResult<ProductPreview>> Preview(PreviewRequest r, [FromServices] IProductPageReader reader, CancellationToken ct)
    {
        var preview = await reader.ReadAsync(r.Url, ct);
        return preview is null
            ? Problem(detail: "Não consegui ler esta página. Preencha os dados manualmente.", statusCode: StatusCodes.Status422UnprocessableEntity)
            : Ok(preview);
    }
}
