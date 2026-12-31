namespace MerchantSkill.Tests;

public class TradeGearTests
{
    [Theory]
    [InlineData("Wooden Backpack", 1.10f)]
    [InlineData("Trader's Wooden Backpack", 1.15f)]
    [InlineData("Traders Backpack Medium", 1.15f)]
    [InlineData("Traders Backpack Large", 1.20f)]
    [InlineData("Shopkeeper goods bag", 1.20f)]
    [InlineData("Shopkeepers Backpack", 1.20f)]
    public void ListedMerchantPacksHaveTheirMultiplier(string name, float expected)
    {
        Assert.True(TradeGear.TryListed(name, out float multiplier));
        Assert.Equal(expected, multiplier);
    }

    [Theory]
    [InlineData("Trader's Leathers", 1.20f)]
    [InlineData("Noble's Robe", 1.15f)]
    [InlineData("Noble's Trousers", 1.05f)]
    [InlineData("Cargopants", 1.05f)]
    [InlineData("Cargopants (colored)", 1.05f)]
    [InlineData("Monk Pants", 1.05f)]
    [InlineData("Cap", 1.05f)]
    [InlineData("Square Goggles", 1.05f)]
    [InlineData("Wool Hat", 1.05f)]
    [InlineData("Straw Hat", 1.05f)]
    [InlineData("Sandogasa", 1.05f)]
    [InlineData("Cloth Shirt", 1.05f)]
    [InlineData("Black Cloth Shirt", 1.05f)]
    [InlineData("Turtleneck", 1.05f)]
    [InlineData("Dyed Turtleneck", 1.05f)]
    [InlineData("White Vest", 1.05f)]
    [InlineData("Leather Hive Vest", 1.05f)]
    [InlineData("Drifter's Boots", 1.05f)]
    public void ListedClothesHaveTheirMultiplier(string name, float expected)
    {
        Assert.True(TradeGear.TryListed(name, out float multiplier));
        Assert.Equal(expected, multiplier);
    }

    [Theory]
    [InlineData("Small Backpack")]
    [InlineData("Large Backpack")]
    [InlineData("Thieves Backpack")]
    [InlineData("Old Traders backpack large")]
    [InlineData("Cargopants [padded]")]
    [InlineData("Cargopants [reinforced]")]
    [InlineData("Cargopants [sneaky chain]")]
    [InlineData("Leather Turtleneck")]
    [InlineData("Leather Vest")]
    [InlineData("Drifter's Leather Jacket")]
    public void OtherGearHasNoListedMultiplier(string name)
    {
        Assert.False(TradeGear.TryListed(name, out float multiplier));
        Assert.Equal(1f, multiplier);
    }

    [Fact]
    public void WornPiecesMultiplyLikeOtherGearFactors()
    {
        float worn = TradeGear.Combine(1.20f, 1.05f, 1.05f, 1.20f);
        Assert.Equal(1.5876f, worn, 3);
        Assert.Equal(79.38f, TradeGear.Effective(50f, worn), 2);
    }

    [Theory]
    [InlineData(10f, 1.20f, 12f)]
    [InlineData(50f, 1.20f, 60f)]
    [InlineData(100f, 1.20f, 120f)]
    [InlineData(10f, 1.10f, 11f)]
    [InlineData(50f, 1.15f, 57.5f)]
    [InlineData(40f, 1f, 40f)]
    public void EffectiveLevelScalesTheStoredSkill(float stored, float multiplier, float expected)
    {
        Assert.Equal(expected, TradeGear.Effective(stored, multiplier), 3);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void BrokenMultiplierCountsAsOne(float multiplier)
    {
        Assert.Equal(1f, TradeGear.Sanitize(multiplier));
        Assert.Equal(25f, TradeGear.Effective(25f, multiplier));
    }

    [Fact]
    public void TooltipUsesTheSameTwoDecimalFactorAsBackpackEffects()
    {
        Assert.Equal("1.20x", TradeGear.Format(1.2f));
        Assert.Equal("1.10x", TradeGear.Format(1.1f));
        Assert.Equal("1.15x", TradeGear.Format(1.15f));
    }

    [Fact]
    public void GearRaisesTheSellBonusWithoutChangingTheStoredLevel()
    {
        float stored = 50f;
        float effective = TradeGear.Effective(stored, 1.20f);
        Assert.Equal(60f, effective, 3);
        Assert.Equal(1250, TradePricing.ApplySellBonus(1000, stored, 0.005f));
        Assert.Equal(1300, TradePricing.ApplySellBonus(1000, effective, 0.005f));
    }

    [Fact]
    public void DisabledGearModifiersLeaveTheStoredLevel()
    {
        float stored = 50f;
        float worn = TradeGear.Combine(1.20f, 1.05f);
        Assert.Equal(1f, TradeGear.Applied(worn, enabled: false));
        Assert.Equal(stored, TradeGear.Effective(stored, TradeGear.Applied(worn, enabled: false)));
        Assert.Equal(1250, TradePricing.ApplySellBonus(1000, stored, 0.005f));
        Assert.True(TradeGear.Applied(worn, enabled: true) > 1f);
    }
}
