using Knowletter.Domain.Common;

namespace Knowletter.Domain.Events;

public enum CategoryStatus
{
    Open,
    Funded,    // o dinheiro contribuído alcançou a meta
    Purchased  // alguém comprou uma das opções
}

public sealed class Category
{
    private readonly List<ProductOption> _options = [];
    private readonly List<Contribution> _contributions = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    // Preenchida na primeira contribuição, para a barra não andar para trás quando
    // alguém adiciona uma opção mais cara.
    public decimal? FrozenGoal { get; private set; }

    // Token de concorrência: duas contribuições simultâneas não podem passar da meta.
    public int Version { get; private set; }

    public IReadOnlyCollection<ProductOption> Options => _options;
    public IReadOnlyCollection<Contribution> Contributions => _contributions;

    private Category() { }

    internal Category(string name, DateTime nowUtc)
    {
        Id = Guid.NewGuid();
        Name = name;
        CreatedAtUtc = nowUtc;
    }

    private IEnumerable<Contribution> Active => _contributions.Where(c => c.Status != ContributionStatus.Cancelled);

    public bool HasActiveContributions => Active.Any();

    public decimal Goal => FrozenGoal
        ?? (_options.Count == 0 ? 0 : Math.Round(_options.Average(o => o.TotalPrice), 2, MidpointRounding.AwayFromZero));

    public decimal Raised => Active.Where(c => c.Type == ContributionType.Money).Sum(c => c.Amount);

    public decimal Remaining => Status == CategoryStatus.Open ? Math.Max(Goal - Raised, 0) : 0;

    public CategoryStatus Status
    {
        get
        {
            if (Active.Any(c => c.Type == ContributionType.Purchase))
                return CategoryStatus.Purchased;

            return Goal > 0 && Raised >= Goal ? CategoryStatus.Funded : CategoryStatus.Open;
        }
    }

    // Arredonda para baixo: só mostra 100% quando fechou de verdade.
    public int ProgressPercent => Status != CategoryStatus.Open ? 100
        : Goal == 0 ? 0
        : (int)Math.Floor(Raised * 100 / Goal);

    public void Rename(string name) => Name = Guard.Required(name, "Nome da categoria", 80);

    public ProductOption AddOption(ProductDetails details, DateTime nowUtc)
    {
        if (_options.Count >= 20)
            throw new DomainException("Cada categoria aceita no máximo 20 opções.");

        var option = new ProductOption(details, nowUtc);
        _options.Add(option);
        return option;
    }

    public void UpdateOption(Guid optionId, ProductDetails details) => GetOption(optionId).Update(details);

    public void RemoveOption(Guid optionId)
    {
        var option = GetOption(optionId);
        if (Active.Any(c => c.OptionId == optionId))
            throw new DomainException("Esta opção foi comprada. Cancele a contribuição antes de removê-la.");

        _options.Remove(option);
    }

    public Contribution ContributeMoney(string contributorName, string? message, decimal amount, DateTime nowUtc)
    {
        EnsureOpen();

        var value = Guard.Money(amount, "Valor");
        if (value <= 0)
            throw new DomainException("Informe um valor maior que zero.");
        if (value > Remaining)
            throw new DomainException($"Faltam apenas R$ {Remaining.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} nesta categoria.");

        return Add(ContributionType.Money, null, contributorName, message, value, nowUtc);
    }

    public Contribution RegisterPurchase(Guid optionId, string contributorName, string? message, DateTime nowUtc)
    {
        EnsureOpen();
        var option = GetOption(optionId);
        return Add(ContributionType.Purchase, option.Id, contributorName, message, option.TotalPrice, nowUtc);
    }

    public void ConfirmContribution(Guid contributionId)
    {
        GetContribution(contributionId).Confirm();
        Version++;
    }

    public void CancelContribution(Guid contributionId)
    {
        GetContribution(contributionId).Cancel();
        if (!HasActiveContributions)
            FrozenGoal = null;
        Version++;
    }

    public ProductOption GetOption(Guid optionId) =>
        _options.FirstOrDefault(o => o.Id == optionId)
        ?? throw new DomainException("Opção não encontrada.");

    private Contribution GetContribution(Guid contributionId) =>
        _contributions.FirstOrDefault(c => c.Id == contributionId)
        ?? throw new DomainException("Contribuição não encontrada.");

    private void EnsureOpen()
    {
        if (Goal <= 0)
            throw new DomainException("Esta categoria ainda não tem opções com preço.");
        if (Status != CategoryStatus.Open)
            throw new DomainException("Esta categoria já foi fechada.");
    }

    private Contribution Add(ContributionType type, Guid? optionId, string contributorName, string? message, decimal amount, DateTime nowUtc)
    {
        var contribution = new Contribution(
            type,
            optionId,
            Guard.Required(contributorName, "Seu nome", 80),
            Guard.Optional(message, "Mensagem", 500),
            amount,
            nowUtc);

        FrozenGoal = Goal;
        _contributions.Add(contribution);
        Version++;
        return contribution;
    }
}
