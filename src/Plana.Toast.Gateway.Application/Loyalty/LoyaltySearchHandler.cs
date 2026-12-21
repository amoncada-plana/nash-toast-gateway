using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// LOYALTY_SEARCH by name, phone or email (UC-01). Returns names only: never balances, phone or email (D-20). The player
/// checks run when Toast sends the chosen account in LOYALTY_INQUIRE.
/// </summary>
public sealed class LoyaltySearchHandler(IPlayerSystemResolver systems, IPlayerTokenService tokens) : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltySearch;

    /// <inheritdoc />
    public async Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wanted = request.Transaction.SearchTransactionInformation?.SearchCriteria;
        var criteria = new PlayerSearchCriteria(
            Clean(wanted?.FirstName), Clean(wanted?.LastName), Clean(wanted?.Phone), Clean(wanted?.Email));
        if (criteria is { FirstName: null, LastName: null, Phone: null, Email: null })
        {
            return Result<LoyaltyTransactionResponse>.Failure(LoyaltyErrors.InvalidRequest);
        }

        var property = request.Property;
        var found = await systems.GetLookup(property.PlayerSystem)
            .SearchAsync(criteria, property, cancellationToken).ConfigureAwait(false);
        if (found.IsFailure)
        {
            return Result<LoyaltyTransactionResponse>.Failure(found.Error);
        }

        return Result<LoyaltyTransactionResponse>.Success(new LoyaltyTransactionResponse
        {
            TransactionStatus = LoyaltyTransactionStatus.Accept,
            SearchResponse = new ResponseSearch
            {
                Accounts =
                [
                    .. found.Value.Select(p => new AccountInfo
                    {
                        Identifier = tokens.Protect(new PlayerToken(property.Id, p.Player, PlayerLookupMethod.Search)),
                        FirstName = p.FirstName,
                        LastName = p.LastName,
                    }),
                ],
            },
        });
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
