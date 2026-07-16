// Marca uma action como "só o dono da wishlist pode chamar". Substitui o antigo AuthorizeRoleAttribute
// genérico com um enum de roles (Owner/User/Visitor): depois de remover WishlistContributor (nunca
// chegou a ser implementado), a única regra real que sobrou era "é dono ou não é" — então o atributo
// agora diz exatamente isso, sem um enum de papéis que não tinha mais consumidor.
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireWishlistOwnerAttribute : Attribute
{
}
