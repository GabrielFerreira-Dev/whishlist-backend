using Knowletter.Domain.Events;

namespace Knowletter.Application.Events;

public sealed record OptionView(Guid Id, string Title, string? Url, string? Store, string? Brand, string? ImageUrl,
    decimal Price, decimal Shipping, decimal TotalPrice)
{
    public static OptionView From(ProductOption o) =>
        new(o.Id, o.Title, o.Url, o.Store, o.Brand, o.ImageUrl, o.Price, o.Shipping, o.TotalPrice);
}

// ---------- Visão do organizador ----------

public sealed record ContributionView(Guid Id, string Type, string Status, string ContributorName, string? Message,
    decimal Amount, Guid? OptionId, string? OptionTitle, DateTime CreatedAtUtc);

public sealed record OwnerCategoryView(Guid Id, string Name, string Status, int ProgressPercent, decimal Goal,
    decimal Raised, IReadOnlyList<OptionView> Options, IReadOnlyList<ContributionView> Contributions)
{
    public static OwnerCategoryView From(Category c) => new(
        c.Id, c.Name, c.Status.ToString(), c.ProgressPercent, c.Goal, c.Raised,
        c.Options.OrderBy(o => o.CreatedAtUtc).Select(OptionView.From).ToList(),
        c.Contributions.OrderByDescending(x => x.CreatedAtUtc).Select(x => new ContributionView(
            x.Id, x.Type.ToString(), x.Status.ToString(), x.ContributorName, x.Message, x.Amount, x.OptionId,
            c.Options.FirstOrDefault(o => o.Id == x.OptionId)?.Title, x.CreatedAtUtc)).ToList());
}

public sealed record OwnerEventView(Guid Id, string Name, string? Description, DateOnly? Date, string? PixKey,
    string ShareToken, int ProgressPercent, IReadOnlyList<OwnerCategoryView> Categories)
{
    public static OwnerEventView From(GiftEvent e) => new(
        e.Id, e.Name, e.Description, e.Date, e.PixKey, e.ShareToken, e.ProgressPercent,
        e.Categories.OrderBy(c => c.CreatedAtUtc).Select(OwnerCategoryView.From).ToList());
}

public sealed record EventSummary(Guid Id, string Name, DateOnly? Date, int ProgressPercent, int CategoryCount);

// ---------- Visão do visitante: sem nomes, mensagens, valores arrecadados ou opção comprada ----------

public sealed record PublicCategoryView(Guid Id, string Name, string Status, int ProgressPercent, decimal Goal,
    decimal Remaining, IReadOnlyList<OptionView> Options);

public sealed record PublicEventView(string Name, string? Description, DateOnly? Date, int ProgressPercent,
    IReadOnlyList<PublicCategoryView> Categories)
{
    public static PublicEventView From(GiftEvent e) => new(
        e.Name, e.Description, e.Date, e.ProgressPercent,
        e.Categories.OrderBy(c => c.CreatedAtUtc).Select(c => new PublicCategoryView(
            c.Id, c.Name, c.Status.ToString(), c.ProgressPercent, c.Goal, c.Remaining,
            c.Options.OrderBy(o => o.CreatedAtUtc).Select(OptionView.From).ToList())).ToList());
}

// A chave Pix só é entregue a quem registrou uma contribuição em dinheiro.
public sealed record ContributionReceipt(string? PixKey, PublicEventView Event);
