using Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Postings;

public sealed class NConnectValuePostingContractTests : ValuePostingContractTests, IDisposable
{
    private readonly NConnectSimulator _simulator = new();

    protected override PlayerRef KnownPlayer { get; } = new("NCONNECT", NConnectSimulator.PlayerId);

    protected override IValuePosting Working() => _simulator.WithOasisPostings().Postings;

    protected override IValuePosting Unavailable()
    {
        _simulator.Post(NConnectSimulator.Text(500));
        _simulator.Respond(
            $"PlayerInfo/{NConnectSimulator.PlayerId}/Accounts/{CompsAccountKey}/Transactions/ExternalTransactions/D0000000000000000A1",
            NConnectSimulator.ErrorBody(500, ""));
        return _simulator.Postings;
    }

    public void Dispose() => _simulator.Dispose();
}
