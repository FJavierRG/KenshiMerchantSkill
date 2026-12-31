namespace MerchantSkill.Tests;

public class TradeTravelTests
{
    [Fact]
    public void StandingStillIsNotMoving()
    {
        Assert.False(TradeTravel.IsMoving(0f, 0f));
        Assert.False(TradeTravel.IsMoving(0.05f, 0.05f));
        Assert.True(TradeTravel.IsMoving(0.2f, 0f));
    }

    [Fact]
    public void GearWithoutABonusGivesNoTravelShare()
    {
        Assert.Equal(0f, TradeTravel.GearShare(1f));
        Assert.Equal(0f, TradeTravel.GearShare(0f));
        Assert.Equal(0.20f, TradeTravel.GearShare(1.20f), 3);
    }

    [Fact]
    public void DefaultRateGivesAboutPointThreeSevenFiveXpPerHourWithTheReferenceOutfit()
    {
        float amount = TradeTravel.Amount(1, TradeTravel.ReferenceOutfit, TradeTravel.DefaultXpPerHour, 1f);
        Assert.Equal(0.375f, amount, 3);
    }

    [Theory]
    [InlineData(1.05f, 0.025f)]
    [InlineData(1.10f, 0.05f)]
    [InlineData(1.20f, 0.10f)]
    [InlineData(1.75f, 0.375f)]
    public void TravelXpScalesWithWornGearAboveOne(float worn, float expected)
    {
        Assert.Equal(expected, TradeTravel.Amount(1, worn, TradeTravel.DefaultXpPerHour, 1f), 5);
    }

    [Fact]
    public void TravelXpNeedsTimeGearAndAPositiveRate()
    {
        Assert.Equal(0f, TradeTravel.Amount(0, 1.75f, TradeTravel.DefaultXpPerHour, 1f));
        Assert.Equal(0f, TradeTravel.Amount(1, 1f, TradeTravel.DefaultXpPerHour, 1f));
        Assert.Equal(0f, TradeTravel.Amount(1, 1.75f, 0f, 1f));
        Assert.Equal(0f, TradeTravel.Amount(1, 1.75f, TradeTravel.DefaultXpPerHour, 0f));
    }

    [Fact]
    public void ExperienceMultiplierScalesTravelXp()
    {
        float once = TradeTravel.Amount(1, 1.20f, TradeTravel.DefaultXpPerHour, 1f);
        float twice = TradeTravel.Amount(1, 1.20f, TradeTravel.DefaultXpPerHour, 2f);
        Assert.Equal(once * 2f, twice, 5);
    }

    [Fact]
    public void OneTickIsAFractionOfAGameHour()
    {
        double hours = TradeTravel.HoursOfTick(1f / 30f);
        Assert.True(hours > 0);
        Assert.True(hours < 0.001);
        Assert.Equal(0, TradeTravel.HoursOfTick(0f));
    }
}
