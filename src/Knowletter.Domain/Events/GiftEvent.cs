using System.Security.Cryptography;
using Knowletter.Domain.Common;

namespace Knowletter.Domain.Events;

// Aggregate Root: um evento (casamento, aniversário...) e as categorias de presentes dele.
public sealed class GiftEvent
{
    private readonly List<Category> _categories = [];

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateOnly? Date { get; private set; }
    public string? PixKey { get; private set; }
    public string ShareToken { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<Category> Categories => _categories;

    private GiftEvent() { }

    public static GiftEvent Create(Guid ownerId, string name, string? description, DateOnly? date, string? pixKey, DateTime nowUtc)
    {
        var giftEvent = new GiftEvent
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            ShareToken = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)),
            CreatedAtUtc = nowUtc,
        };
        giftEvent.Update(name, description, date, pixKey);
        return giftEvent;
    }

    public void Update(string name, string? description, DateOnly? date, string? pixKey)
    {
        Name = Guard.Required(name, "Nome do evento", 120);
        Description = Guard.Optional(description, "Descrição", 1000);
        Date = date;
        PixKey = Guard.Optional(pixKey, "Chave Pix", 140);
    }

    // Média das categorias ponderada pelo valor: uma geladeira pesa mais que uma torradeira.
    // Categorias sem opções ainda não têm meta e ficam de fora.
    public int ProgressPercent
    {
        get
        {
            var withGoal = _categories.Where(c => c.Goal > 0).ToList();
            var total = withGoal.Sum(c => c.Goal);
            if (total == 0)
                return 0;

            var reached = withGoal.Sum(c => c.Status == CategoryStatus.Open ? Math.Min(c.Raised, c.Goal) : c.Goal);
            return (int)Math.Floor(reached * 100 / total);
        }
    }

    public Category AddCategory(string name, DateTime nowUtc)
    {
        var category = new Category(Guard.Required(name, "Nome da categoria", 80), nowUtc);
        _categories.Add(category);
        return category;
    }

    public Category GetCategory(Guid categoryId) =>
        _categories.FirstOrDefault(c => c.Id == categoryId)
        ?? throw new DomainException("Categoria não encontrada.");

    public void RemoveCategory(Guid categoryId)
    {
        var category = GetCategory(categoryId);
        if (category.HasActiveContributions)
            throw new DomainException("Cancele as contribuições antes de remover a categoria.");

        _categories.Remove(category);
    }
}
