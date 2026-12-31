namespace MerchantSkill.Tests;

public class TradePricingTests
{
    [Theory]
    [InlineData(0, 1000, 1000)]
    [InlineData(25, 1000, 1125)]
    [InlineData(50, 1000, 1250)]
    [InlineData(75, 1000, 1375)]
    [InlineData(100, 1000, 1500)]
    [InlineData(120, 1000, 1600)]
    public void SellBonusByLevel(float level, long price, long expected)
    {
        Assert.Equal(expected, TradePricing.ApplySellBonus(price, level, 0.005f));
    }

    [Fact]
    public void TruncatesFractionalCats()
    {
        Assert.Equal(1126, TradePricing.ApplySellBonus(1001, 25, 0.005f));
        Assert.Equal(100, TradePricing.ApplySellBonus(100, 0, 0.005f));
    }

    [Fact]
    public void FractionalLevelChangesTheBonus()
    {
        long at33 = TradePricing.ApplySellBonus(1200, 33.0f, 0.005f);
        long at339 = TradePricing.ApplySellBonus(1200, 33.90002f, 0.005f);
        Assert.True(TradePricing.Bonus(33.90002f, 0.005f) > TradePricing.Bonus(33.0f, 0.005f));
        Assert.True(at339 > at33);
    }

    [Fact]
    public void SameTownPurchaseHasNoBonus()
    {
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        var town = new TownKey("squin", "Squin");
        Assert.False(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
    }

    [Fact]
    public void OtherTownPurchaseHasBonus()
    {
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        var town = new TownKey("heng", "Heng");
        Assert.True(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
    }

    [Fact]
    public void CraftedBonusDependsOnSetting()
    {
        var tag = new TradeTag(1, OriginKind.Crafted, TownIdentity.CustomId, 0);
        var town = new TownKey("heng", "Heng");
        Assert.True(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
        Assert.False(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: false));
    }

    [Fact]
    public void CraftedInSameTownHasNoBonus()
    {
        var tag = new TradeTag(1, OriginKind.Crafted, "squin", 0);
        var town = new TownKey("squin", "Squin");
        Assert.False(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
        Assert.True(TradePricing.IsLocalSale(tag, town));
    }

    [Fact]
    public void CustomCraftHasBonusInAnyTown()
    {
        var tag = new TradeTag(1, OriginKind.Crafted, TownIdentity.CustomId, 0);
        Assert.True(TradePricing.EligibleForRegionalBonus(tag, new TownKey("squin", "Squin"), craftedBonus: true));
        Assert.False(TradePricing.IsLocalSale(tag, new TownKey("squin", "Squin")));
    }

    [Fact]
    public void UnknownOriginHasNoBonus()
    {
        var tag = new TradeTag(1, OriginKind.Unknown, "", 0);
        var town = new TownKey("heng", "Heng");
        Assert.False(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
    }

    [Fact]
    public void UnknownDestinationHasNoBonus()
    {
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        Assert.False(TradePricing.EligibleForRegionalBonus(tag, default, craftedBonus: true));
    }

    [Fact]
    public void LockedGoodsDoNotGetRegionalBonus()
    {
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 99);
        var town = new TownKey("heng", "Heng");
        Assert.True(TradePricing.EligibleForRegionalBonus(tag, town, craftedBonus: true));
        Assert.True(tag.LockActive(10));
        Assert.False(TradePricing.CanReceiveBonus(tag, town, 10, craftedBonus: true));
        Assert.True(TradePricing.CanReceiveBonus(tag, town, 99, craftedBonus: true));
    }

    [Fact]
    public void OnlyUnstolenTradeGoodsArePureTrade()
    {
        Assert.True(TradeGoods.IsPureTrade(tradeItem: true, stolen: false));
        Assert.False(TradeGoods.IsPureTrade(tradeItem: true, stolen: true));
        Assert.False(TradeGoods.IsPureTrade(tradeItem: false, stolen: false));
        Assert.False(TradeGoods.IsPureTrade(tradeItem: false, stolen: true));
    }

    [Fact]
    public void LockedRepurchaseKeepsTheSalePrice()
    {
        Assert.Equal(1100, TradePricing.PinnedBuyPrice(1000, 1100, 1));
        Assert.Equal(3300, TradePricing.PinnedBuyPrice(3000, 1100, 3));
        Assert.Equal(1200, TradePricing.PinnedBuyPrice(1200, 1100, 1));
        Assert.Equal(1000, TradePricing.PinnedBuyPrice(1000, 0, 1));
    }
}
