using FluentValidation;

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Api.Inbound;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Infrastructure;
using Plana.Toast.Gateway.Infrastructure.Security;

namespace Plana.Toast.Gateway.Api.Loyalty;

/// <summary>Registers and maps the loyalty endpoint. Player-system adapters are registered separately.</summary>
internal static class LoyaltyRegistration
{
    /// <summary>Services of the loyalty endpoint, with options bound to <paramref name="configuration"/>.</summary>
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
        // CheckOfferProvider (P1.8.2) replaces this together with the REDEEM posting (P1.8.3): until REDEEM debits OASIS it rejects
        // every redemption, so offering one now would show staff a discount that is removed at payment (D-39).
        services.AddSingleton<ILoyaltyOfferProvider, NoLoyaltyOffers>();
        services.AddScoped<PlayerIdentification>();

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
