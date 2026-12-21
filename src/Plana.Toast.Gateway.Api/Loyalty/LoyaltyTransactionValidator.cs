using FluentValidation;

using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Api.Loyalty;

/// <summary>
/// Checks the parts of the body each supported type needs. The body type must equal the header type, which is passed as
/// <see cref="HeaderType"/> in the context data.
/// </summary>
internal sealed class LoyaltyTransactionValidator : AbstractValidator<LoyaltyTransaction>
{
    /// <summary>Context-data key of the type in the Toast-Transaction-Type header.</summary>
    public const string HeaderType = nameof(HeaderType);

    private const int MaxIdentifierLength = 512;
    private const int MaxCriterionLength = 255;
    private const int MaxTransactionIdLength = 100;

    public LoyaltyTransactionValidator()
    {
        RuleFor(t => t.ToastTransactionType)
            .Must((_, type, context) => type is null || type.Equals(context.RootContextData[HeaderType]));

        When((_, context) => context.RootContextData[HeaderType] is LoyaltyTransactionType.LoyaltyInquire, () =>
        {
            RuleFor(t => t.CheckTransactionInformation).NotNull();
            RuleFor(t => t.CheckTransactionInformation!.LoyaltyIdentifier)
                .NotEmpty()
                .MaximumLength(MaxIdentifierLength)
                .When(t => t.CheckTransactionInformation is not null);
        });

        When((_, context) => context.RootContextData[HeaderType] is LoyaltyTransactionType.LoyaltySearch, () =>
            RuleFor(t => t.SearchTransactionInformation).Must(s => HasCriteria(s?.SearchCriteria)));

        // The identifier is required only with redemptions: Toast does not say whether REDEEM is also sent for a check
        // without a loyalty account, and refusing that one could disturb an ordinary payment.
        When((_, context) => context.RootContextData[HeaderType] is LoyaltyTransactionType.LoyaltyRedeem, () =>
        {
            RuleFor(t => t.CheckTransactionInformation).NotNull();
            RuleFor(t => t.CheckTransactionInformation!.LoyaltyIdentifier)
                .NotEmpty()
                .MaximumLength(MaxIdentifierLength)
                .When(t => t.CheckTransactionInformation?.Redemptions is { Count: > 0 });
        });

        When((_, context) => context.RootContextData[HeaderType] is LoyaltyTransactionType.LoyaltyReverse, () =>
        {
            RuleFor(t => t.ReverseTransactionInformation).NotNull();
            RuleFor(t => t.ReverseTransactionInformation!.TransactionId)
                .NotEmpty()
                .MaximumLength(MaxTransactionIdLength)
                .When(t => t.ReverseTransactionInformation is not null);
        });
    }

    // ',' and '=' separate search terms in nConnect, so a value with one of them cannot be searched safely.
    private static bool HasCriteria(AccountSearchCriteria? criteria)
    {
        if (criteria is null)
        {
            return false;
        }

        string?[] all = [criteria.FirstName, criteria.LastName, criteria.Phone, criteria.Email];
        string[] values = [.. all.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!)];
        return values.Length > 0
            && values.All(v => v.Length <= MaxCriterionLength && v.AsSpan().IndexOfAny(',', '=') < 0)
            && (string.IsNullOrWhiteSpace(criteria.Phone) || (criteria.Phone.Length == 10 && criteria.Phone.All(char.IsAsciiDigit)));
    }
}
