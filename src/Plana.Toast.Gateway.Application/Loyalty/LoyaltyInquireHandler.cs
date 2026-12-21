using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// LOYALTY_INQUIRE: identifies the player and shows the balances (UC-01). Always reads fresh data, also for a repeated
/// request (D-41): it moves no money.
/// </summary>
public sealed class LoyaltyInquireHandler(
    PlayerIdentification identification, IPlayerTokenService tokens, ILoyaltyOfferProvider offerProvider) : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltyInquire;

    /// <inheritdoc />
    public async Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var check = request.Transaction.CheckTransactionInformation;
        if (check?.LoyaltyIdentifier is not { Length: > 0 } identifier)
        {
            return Result<LoyaltyTransactionResponse>.Failure(LoyaltyErrors.InvalidRequest);
        }

        var identified = await identification.IdentifyAsync(identifier, request.Property, cancellationToken).ConfigureAwait(false);
        if (identified.IsFailure)
        {
            return Result<LoyaltyTransactionResponse>.Failure(identified.Error);
        }

        var player = identified.Value;
        var snapshot = player.Snapshot;
        var offers = await offerProvider.GetOffersAsync(player, request, cancellationToken).ConfigureAwait(false);

        return LoyaltyResponses.Accept(new ResponseCheck
        {
            AccountInfo = new AccountInfo
            {
                Identifier = tokens.Protect(new PlayerToken(request.Property.Id, snapshot.Player, player.Method)),
                FirstName = snapshot.FirstName,
                LastName = snapshot.LastName,
                PointsBalance = player.CanShowBalances ? BalanceTemplate.FormatPoints(snapshot) : null,
            },
            Offers = offers.Offers,
            AppliedRedemptions = offers.Applied,
            RejectedRedemptions = offers.Rejected,
            UserMessage = player.CanShowBalances
                ? BalanceTemplate.Render(request.Property.BalanceDisplayTemplate, snapshot)
                : null,
            RedemptionLimit = new RedemptionLimit { MaxRedemptions = offers.MaxRedemptions },
        });
    }
}
