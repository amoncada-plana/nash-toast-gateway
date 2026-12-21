using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Players;

public sealed class BalanceDisplayTests
{
    private const string Template = "Comp {Comp} · Points {Points} (≈ {PointsAsDollars})";

    [Theory]
    [InlineData(12_500, 100, "125.00")]
    [InlineData(12_500, 400, "31.25")]
    [InlineData(399, 400, "0.99")] // 99.75 cents: down, never up
    [InlineData(3, 400, "0.00")]
    [InlineData(0, 100, "0.00")]
    public void Points_ConvertDownToTheCent(long points, int rate, string dollars) =>
        Assert.Equal(dollars, PointsConversion.ToDollars(Points.From(points), rate).ToString());

    [Theory]
    [InlineData(100, true)]
    [InlineData(400, true)]
    [InlineData(0, false)]
    [InlineData(-100, false)]
    [InlineData(150, false)]
    public void Rate_MustBePositiveMultipleOf100(int rate, bool valid) =>
        Assert.Equal(valid, PointsConversion.IsValidRate(rate));

    [Fact]
    public void Render_FillsTemplate() =>
        Assert.Equal("Comp $45.00 · Points 12,500 (≈ $125.00)", BalanceTemplate.Render(Template, InMemoryPlayerLookup.Player()));

    [Fact]
    public void Render_NeverShowsMoreThanThePlayerCanSpend()
    {
        var player = InMemoryPlayerLookup.Player() with
        {
            Points = new PlayerAccountBalance(-50m, false, false),
            Comps = new PlayerAccountBalance(1_234.569m, false, false),
        };

        Assert.Equal("Comp $1,234.56 · Points 0 (≈ $0.00)", BalanceTemplate.Render(Template, player));
    }

    [Fact]
    public void Render_WithoutAccountsOrRate()
    {
        var player = InMemoryPlayerLookup.Player() with { Points = null, Comps = null, PointsPerDollar = null };

        Assert.Equal("Comp $0.00 · Points 0 (≈ n/a)", BalanceTemplate.Render(Template, player));
    }

    [Fact]
    public void Promo_IsATemplateChangeOnly()
    {
        var player = InMemoryPlayerLookup.Player() with { Promo = new PlayerAccountBalance(5m, false, false) };

        Assert.Equal("Promo $5.00", BalanceTemplate.Render("Promo {Promo}", player));
    }

    [Theory]
    [InlineData(Template, true)]
    [InlineData("no placeholders", true)]
    [InlineData("", false)]
    [InlineData("{Unknown}", false)]
    [InlineData("{comp}", false)]
    [InlineData("{Comp", false)]
    [InlineData("Comp}", false)]
    public void Template_IsValidated(string template, bool valid) => Assert.Equal(valid, BalanceTemplate.Validate(template) is null);

    [Fact]
    public void Template_HasAMaximumLength() => Assert.NotNull(BalanceTemplate.Validate(new string('x', BalanceTemplate.MaxLength + 1)));
}
