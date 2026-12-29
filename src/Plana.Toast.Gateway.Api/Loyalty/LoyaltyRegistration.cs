using FluentValidation;

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Api.Inbound;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Infrastructure;
using Plana.Toast.Gateway.Infrastructure.Security;

namespace Plana.Toast.Gateway.Api.Loyalty;

/// <summary>Registers and maps the loyalty endpoint. Player-system adapters are registered separately.</summary>
internal static class LoyaltyRegistration
{
    /// <summary>
    /// Services of the loyalty endpoint, with options bound to <paramref name="configuration"/>. Needs the database services
    /// (ledger, check lock, identifier hasher, menu tags) registered separately.
    /// </summary>
    public static IServiceCollection AddLoyalty(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<ToastInboundOptions>, ToastInboundOptionsValidator>());
        services.AddOptions<ToastInboundOptions>().BindConfiguration(ToastInboundOptions.SectionName).ValidateOnStart();
        services.AddPropertySettings().Bind(configuration);
        services.AddPlayerTokens().BindConfiguration(PlayerTokenOptions.SectionName);

        services.AddSingleton<IInboundAuthenticator, StaticApiKeyAuthenticator>();
        services.AddSingleton<IValidator<LoyaltyTransaction>, LoyaltyTransactionValidator>();
        services.AddSingleton<ICardValueParser, DigitsCardValueParser>();
        // The same rules make the INQUIRE offers and judge the REDEEM redemptions again (D-51).
        services.AddScoped<ILoyaltyOfferProvider, CheckOfferProvider>();

        // Until the D-48 / D-49 limit source is built (P1.8.6) every limit is unreadable, so nothing is offered (D-51 (4)).
        services.TryAddSingleton<IOfferLimitSource, UnreadableOfferLimits>();
        services.AddScoped<PlayerIdentification>();
        services.AddScoped<ToastReplayGuard>();

        // LOYALTY_TRANSFER has no handler on purpose: it is answered as an unsupported type (D-22).
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltyInquireHandler>();
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltySearchHandler>();
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltyRedeemHandler>();
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltyReverseHandler>();
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltyAccrueHandler>();
        services.AddScoped<ILoyaltyTransactionHandler, LoyaltySignupHandler>();
        services.AddScoped<LoyaltyDispatcher>();
        services.AddScoped<LoyaltyEndpoint>();
        return services;
    }

    /// <summary>Maps <c>POST /toast/loyalty</c>.</summary>
    public static void MapLoyalty(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(LoyaltyEndpoint.Route, static (HttpContext context, LoyaltyEndpoint endpoint) => endpoint.HandleAsync(context));
}
