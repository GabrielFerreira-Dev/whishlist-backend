using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/wishlists/{wishlistId}/[controller]")]
public class ItemController : ControllerBase
{
    private readonly AddItemCommandHandler _addHandler;
    private readonly UpdateItemCommandHandler _updateHandler;
    private readonly RemoveItemCommandHandler _removeHandler;
    private readonly GetItemQueryHandler _getHandler;
    private readonly GetWishlistQueryHandler _getWishlistHandler;

    public ItemController(
        AddItemCommandHandler addHandler,
        UpdateItemCommandHandler updateHandler,
        RemoveItemCommandHandler removeHandler,
        GetItemQueryHandler getHandler,
        GetWishlistQueryHandler getWishlistHandler)
    {
        _addHandler = addHandler;
        _updateHandler = updateHandler;
        _removeHandler = removeHandler;
        _getHandler = getHandler;
        _getWishlistHandler = getWishlistHandler;
    }

    [RequireWishlistOwner]
    [HttpPost]
    public async Task<ActionResult<ItemResponse>> CreateItem(Guid wishlistId, [FromBody] CreateItemRequest request)
    {
        var result = await _addHandler.HandleAsync(new AddItemCommand(wishlistId, request.Name, request.Price, request.Currency, request.Url, request.ImageUrl));
        if (result.IsFailure) return result.ToProblem(this);
        return CreatedAtAction(nameof(GetItem), new { wishlistId, id = result.Value.Id }, ItemResponse.From(result.Value));
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<ActionResult<ItemResponse>> GetItem(Guid wishlistId, Guid id)
    {
        var result = await _getHandler.HandleAsync(new GetItemQuery(wishlistId, id));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(ItemResponse.From(result.Value));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<List<ItemResponse>>> GetWishlistItems(Guid wishlistId)
    {
        var result = await _getWishlistHandler.HandleAsync(new GetWishlistQuery(wishlistId));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(result.Value.Items.Select(ItemResponse.From).ToList());
    }

    [RequireWishlistOwner]
    [HttpPut("{id}")]
    public async Task<ActionResult<ItemResponse>> UpdateItem(Guid wishlistId, Guid id, [FromBody] UpdateItemRequest request)
    {
        var result = await _updateHandler.HandleAsync(new UpdateItemCommand(wishlistId, id, request.Name, request.Price, request.Currency, request.Url, request.ImageUrl));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(ItemResponse.From(result.Value));
    }

    [RequireWishlistOwner]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteItem(Guid wishlistId, Guid id)
    {
        var result = await _removeHandler.HandleAsync(new RemoveItemCommand(wishlistId, id));
        return result.ToActionResult(this);
    }
}
