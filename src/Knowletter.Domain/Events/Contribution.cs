using Knowletter.Domain.Common;

namespace Knowletter.Domain.Events;

public enum ContributionType
{
    Money,
    Purchase
}

// Pending já conta na barra; o organizador confirma ou cancela depois de conferir o Pix.
public enum ContributionStatus
{
    Pending,
    Confirmed,
    Cancelled
}

public sealed class Contribution
{
    public Guid Id { get; private set; }
    public ContributionType Type { get; private set; }
    public Guid? OptionId { get; private set; }
    public string ContributorName { get; private set; } = string.Empty;
    public string? Message { get; private set; }
    public decimal Amount { get; private set; }
    public ContributionStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Contribution() { }

    internal Contribution(ContributionType type, Guid? optionId, string contributorName, string? message, decimal amount, DateTime nowUtc)
    {
        Id = Guid.NewGuid();
        Type = type;
        OptionId = optionId;
        ContributorName = contributorName;
        Message = message;
        Amount = amount;
        CreatedAtUtc = nowUtc;
    }

    internal void Confirm()
    {
        if (Status == ContributionStatus.Cancelled)
            throw new DomainException("Uma contribuição cancelada não pode ser confirmada.");

        Status = ContributionStatus.Confirmed;
    }

    internal void Cancel() => Status = ContributionStatus.Cancelled;
}
