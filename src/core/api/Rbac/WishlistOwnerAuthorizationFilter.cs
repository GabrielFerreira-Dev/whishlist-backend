using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

// Filtro de ação (conceito de ASP.NET Core, por isso mora na Api, não em Domain/Application).
// Só sabe de IWishlistRepository (interface de Domain) e do método de domínio wishlist.IsOwnedBy —
// a regra "o que significa ser dono" fica inteira dentro do agregado, aqui só orquestra o HTTP.
public class WishlistOwnerAuthorizationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var requiresOwnership = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<RequireWishlistOwnerAttribute>();
        if (requiresOwnership is null)
        {
            await next();
            return;
        }

        var userIdClaim = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !Guid.TryParse(userIdClaim, out var callerId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!TryGetWishlistId(context, out var wishlistId))
        {
            context.Result = new BadRequestObjectResult("Wishlist id could not be determined from the route.");
            return;
        }

        var wishlistRepository = context.HttpContext.RequestServices.GetRequiredService<IWishlistRepository>();
        var wishlist = await wishlistRepository.GetByIdAsync(WishlistId.From(wishlistId));
        if (wishlist is null)
        {
            context.Result = new NotFoundResult();
            return;
        }

        if (!wishlist.IsOwnedBy(UserId.From(callerId)))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }

    private static bool TryGetWishlistId(ActionExecutingContext context, out Guid wishlistId)
    {
        var routeValues = context.RouteData.Values;

        if (routeValues.TryGetValue("wishlistId", out var wishlistIdValue) &&
            Guid.TryParse(wishlistIdValue?.ToString(), out wishlistId))
        {
            return true;
        }

        if (routeValues.TryGetValue("id", out var idValue) &&
            Guid.TryParse(idValue?.ToString(), out wishlistId))
        {
            return true;
        }

        wishlistId = default;
        return false;
    }
}
