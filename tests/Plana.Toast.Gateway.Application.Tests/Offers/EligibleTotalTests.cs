using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Tests.Offers;

/// <summary>D-13, D-45, D-50. The dinner example: steak $40 and dessert $10 are food, wine $20 is not.</summary>
public sealed class EligibleTotalTests
{
    private const string Food = "group-food";
    private const string Drinks = "group-drinks";
    private const string OurDiscount = "disc-ours";

    private static readonly HashSet<string> NoneOurs = [];
    private static readonly HashSet<string> Ours = [OurDiscount];

    // Only food is tagged "Comp eligible"; nothing is tagged "Points eligible".
    private static readonly MenuEligibility FoodOnlyForComps = new(
        new HashSet<MenuItemKey>(),
        new HashSet<MenuItemKey> { new("steak", Food), new("dessert", Food) });

    private static Selection Item(string item, string group, decimal gross, decimal? net = null, params AppliedDiscount[] discounts) => new()
    {
        Guid = "sel-" + item,
        Item = new ConfigReference { Guid = item },
        ItemGroup = new ConfigReference { Guid = group },
        Quantity = 1,
        PreDiscountPrice = gross,
        Price = net ?? gross,
        AppliedDiscounts = discounts,
    };

    private static Check Dinner(params AppliedDiscount[] checkDiscounts) => new()
    {
        Guid = "check-1",
        Selections = [Item("steak", Food, 40m), Item("wine", Drinks, 20m), Item("dessert", Food, 10m)],
        AppliedDiscounts = checkDiscounts,
    };

    private static Money Comps(Check check, MenuEligibility? menu = null, IReadOnlySet<string>? ours = null) =>
        EligibleTotal.Calculate(check, menu ?? FoodOnlyForComps, PlayerAccountKind.Comps, ours ?? NoneOurs);

    private static AppliedDiscount Discount(string guid, decimal amount, string? state = null) =>
        new() { Guid = guid, DiscountAmount = amount, ProcessingState = state };

    [Fact]
    public void Tagged_OnlyTaggedItemsCount() => Assert.Equal(Money.FromDollars(50m), Comps(Dinner()));

    [Fact]
    public void Untagged_WholeCheckCounts() =>
        Assert.Equal(Money.FromDollars(70m), EligibleTotal.Calculate(Dinner(), FoodOnlyForComps, PlayerAccountKind.Points, NoneOurs));

    [Fact]
    public void OurOwnDiscount_DoesNotChangeTheTotal_WhatEverToastDidToThePrices()
    {
        // Toast spread our $50 over the items in a way that is not documented; preDiscountPrice is unchanged.
        var check = new Check
        {
            Selections = [Item("steak", Food, 40m, net: 11.43m), Item("wine", Drinks, 20m, net: 5.71m), Item("dessert", Food, 10m, net: 2.86m)],
            AppliedDiscounts = [Discount(OurDiscount, 50m, "APPLIED")],
        };

        Assert.Equal(Money.FromDollars(50m), Comps(check, ours: Ours));
    }

    [Fact]
    public void OtherCheckDiscount_IsSubtractedInFull()
    {
        // Manager 10% off the whole check ($7): the exact share on food is unknown, so all of it is subtracted.
        Assert.Equal(Money.FromDollars(43m), Comps(Dinner(Discount("disc-manager", 7m))));
    }

    [Fact]
    public void OtherItemDiscount_IsSubtracted_OnlyFromItsItem()
    {
        var check = new Check
        {
            Selections = [Item("steak", Food, 40m, null, Discount("disc-happy-hour", 5m)), Item("wine", Drinks, 20m, null, Discount("disc-wine", 4m))],
        };

        Assert.Equal(Money.FromDollars(35m), Comps(check));
    }

    [Fact]
    public void ItemDiscount_LargerThanTheItem_NeverGoesBelowZero()
    {
        var check = new Check { Selections = [Item("steak", Food, 40m, null, Discount("d", 55m)), Item("dessert", Food, 10m)] };

        Assert.Equal(Money.FromDollars(10m), Comps(check));
    }

    [Theory]
    [InlineData("VOID")]
    [InlineData("PENDING_VOID")]
    public void DiscountBeingVoided_IsIgnored(string state) =>
        Assert.Equal(Money.FromDollars(50m), Comps(Dinner(Discount("disc-manager", 7m, state))));

    [Fact]
    public void VoidedDeferredAndHouseAccountSelections_NeverCount()
    {
        var check = new Check
        {
            Selections =
            [
                Item("steak", Food, 40m) with { Voided = true },
                Item("dessert", Food, 10m) with { Deferred = true },
                Item("pay", Food, 25m) with { SelectionType = EligibleTotal.HouseAccountPayBalance },
                Item("soup", Food, 8m),
            ],
        };

        Assert.Equal(Money.FromDollars(8m), Comps(check, MenuEligibility.Untagged));
    }

    [Fact]
    public void TaggedMenu_ItemMissingFromTheCopy_OrWithoutGroup_DoesNotCount()
    {
        var check = new Check
        {
            Selections = [Item("new-special", Food, 30m), Item("steak", Food, 40m) with { ItemGroup = null }, Item("dessert", Food, 10m)],
        };

        Assert.Equal(Money.FromDollars(10m), Comps(check));
    }

    [Fact]
    public void SameItemFromAnUntaggedGroup_DoesNotCount()
    {
        var check = new Check { Selections = [Item("steak", "group-bar-menu", 40m)] };

        Assert.Equal(Money.Zero, Comps(check));
    }

    [Fact]
    public void Modifiers_AreNotAdded()
    {
        var check = new Check
        {
            Selections = [Item("steak", Food, 40m) with { Modifiers = [Item("extra-sauce", Food, 3m)] }],
        };

        Assert.Equal(Money.FromDollars(40m), Comps(check, MenuEligibility.Untagged));
    }

    [Fact]
    public void Tax_IsNeverIncluded()
    {
        var check = new Check { Selections = [Item("steak", Food, 40m) with { Tax = 2.80m }], TaxAmount = 2.80m };

        Assert.Equal(Money.FromDollars(40m), Comps(check));
    }

    [Fact]
    public void VoidedCheck_OrNoSelections_IsZero()
    {
        Assert.Equal(Money.Zero, Comps(Dinner() with { Voided = true }));
        Assert.Equal(Money.Zero, Comps(new Check()));
    }

    [Fact]
    public void OtherDiscountsLargerThanTheEligibleItems_GiveZero() =>
        Assert.Equal(Money.Zero, Comps(Dinner(Discount("comp-the-table", 70m))));

    [Fact]
    public void FractionsOfACent_AreRoundedDown() =>
        Assert.Equal(Money.FromDollars(10.33m), Comps(new Check { Selections = [Item("dessert", Food, 10.339m)] }));
}
