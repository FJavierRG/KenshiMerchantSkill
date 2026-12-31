namespace MerchantSkill.Tests;

public class UnitSellQuoteTests
{
    [Fact]
    public void ReturnsRememberedBasePriceOnTheSameTick()
    {
        MerchantSkillRuntime.ClearUnitSells();
        MerchantSkillRuntime.RememberUnitSell("cotton", "merchant.skill=v1|p|heng", 0, 1f, 46, 10);

        Assert.True(MerchantSkillRuntime.TryUnitSellBase("cotton", "merchant.skill=v1|p|heng", 0, 1f, 10, out long price));
        Assert.Equal(46, price);
    }

    [Fact]
    public void HidesAStalePriceAfterTheTradeStopsRefreshing()
    {
        MerchantSkillRuntime.ClearUnitSells();
        MerchantSkillRuntime.RememberUnitSell("cotton", "", 0, 1f, 40, 10);

        Assert.False(MerchantSkillRuntime.TryUnitSellBase("cotton", "", 0, 1f, 20, out _));
    }

    [Fact]
    public void DifferentTownTagsKeepSeparatePrices()
    {
        MerchantSkillRuntime.ClearUnitSells();
        MerchantSkillRuntime.RememberUnitSell("cotton", "a", 0, 1f, 40, 4);
        MerchantSkillRuntime.RememberUnitSell("cotton", "b", 0, 1f, 55, 4);

        Assert.True(MerchantSkillRuntime.TryUnitSellBase("cotton", "a", 0, 1f, 4, out long first));
        Assert.True(MerchantSkillRuntime.TryUnitSellBase("cotton", "b", 0, 1f, 5, out long second));
        Assert.Equal(40, first);
        Assert.Equal(55, second);
    }
}
