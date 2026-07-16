using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class WishlistController : ControllerBase
{
    private readonly CreateWishlistCommandHandler _createHandler;
    private readonly RenameWishlistCommandHandler _renameHandler;
    private readonly DeleteWishlistCommandHandler _deleteHandler;
    private readonly GetWishlistQueryHandler _getHandler;
    private readonly GetOwnerWishlistsQueryHandler _getOwnerWishlistsHandler;

    public WishlistController(
        CreateWishlistCommandHandler createHandler,
        RenameWishlistCommandHandler renameHandler,
        DeleteWishlistCommandHandler deleteHandler,
        GetWishlistQueryHandler getHandler,
        GetOwnerWishlistsQueryHandler getOwnerWishlistsHandler)
    {
        _createHandler = createHandler;
        _renameHandler = renameHandler;
        _deleteHandler = deleteHandler;
        _getHandler = getHandler;
        _getOwnerWishlistsHandler = getOwnerWishlistsHandler;
    }

    [HttpPost]
    public async Task<ActionResult<WishlistResponse>> CreateWishlist([FromBody] CreateWishlistRequest request)
    {
        var ownerId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _createHandler.HandleAsync(new CreateWishlistCommand(ownerId, request.Name, request.Description));
        if (result.IsFailure) return result.ToProblem(this);
        return CreatedAtAction(nameof(GetWishlist), new { id = result.Value.Id }, WishlistResponse.From(result.Value));
    }

    [AllowAnonymous]
    [HttpGet("{id}")]
    public async Task<ActionResult<WishlistResponse>> GetWishlist(Guid id)
    {
        var result = await _getHandler.HandleAsync(new GetWishlistQuery(id));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(WishlistResponse.From(result.Value));
    }

    [HttpGet("owner/{ownerId}")]
    public async Task<ActionResult<List<WishlistResponse>>> GetOwnerWishlists(Guid ownerId)
    {
        var result = await _getOwnerWishlistsHandler.HandleAsync(new GetOwnerWishlistsQuery(ownerId));
        return Ok(result.Value.Select(WishlistResponse.From).ToList());
    }

    [RequireWishlistOwner]
    [HttpPut("{id}")]
    public async Task<ActionResult<WishlistResponse>> UpdateWishlist(Guid id, [FromBody] UpdateWishlistRequest request)
    {
        var result = await _renameHandler.HandleAsync(new RenameWishlistCommand(id, request.Name, request.Description));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(WishlistResponse.From(result.Value));
    }

    [RequireWishlistOwner]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteWishlist(Guid id)
    {
        var result = await _deleteHandler.HandleAsync(new DeleteWishlistCommand(id));
        return result.ToActionResult(this);
    }
}
