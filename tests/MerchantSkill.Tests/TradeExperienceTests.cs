using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Trading;

namespace MerchantSkill.Tests;

public class TradeExperienceTests
{
    [Fact]
    public void AmountScalesWithValueNotClicks()
    {
        float ten = TradeExperience.Amount(10000, 10, 0, 1);
        float once = TradeExperience.Amount(10000, 10, 0, 1);
        float split = 0;
        for (int i = 0; i < 10; i++) split += TradeExperience.Amount(1000, 1, 0, 1);
        Assert.Equal(ten, once);
        Assert.Equal(ten, split);
    }

    [Fact]
    public void BuybackSaleIsFlagged()
    {
        var sale = new TradeSale(1, TradeSaleKind.WindowBuy, "copper", 1, 100,
            new TradeParty(new CharacterId(1, 1), 1, 1),
            new TradeParty(new CharacterId(2, 1), 2, 2),
            "", true, true);
        Assert.True(TradeExperience.IsBuyback(sale));
    }

    [Fact]
    public void WindowBuyAndSellCountAsPlayerTrades()
    {
        var buy = Sale(TradeSaleKind.WindowBuy, buyback: false);
        var sell = Sale(TradeSaleKind.WindowSell, buyback: false);
        Assert.True(TradeExperience.CountsAsPurchase(buy));
        Assert.True(TradeExperience.CountsAsSale(sell));
        Assert.True(TradeExperience.IsPlayerTrade(buy));
    }

    [Fact]
    public void PreBonusValueRemovesSellBonus()
    {
        long paid = TradePricing.ApplySellBonus(1000, 50, 0.005f);
        Assert.Equal(1250, paid);
        Assert.Equal(1000, TradeExperience.PreBonusValue(paid, true, 50, 0.005f));
        Assert.True(TradeExperience.PreBonusValue(paid, true, 50.9f, 0.005f) < 1000);
    }

    [Fact]
    public void NativeCurveRaisesLevelFromZero()
    {
        float next = CharacterStats.CoreGain(0, 1);
        Assert.True(next > 0);
        Assert.True(next < 1.1f);
    }

    [Fact]
    public void NativeCurveSlowsNearCap()
    {
        float low = CharacterStats.CoreGain(1, 1) - 1;
        float high = CharacterStats.CoreGain(90, 1) - 90;
        Assert.True(low > high);
    }

    [Fact]
    public void CharactersKeepIndependentStats()
    {
        var a = new CharacterStats();
        var b = new CharacterStats();
        Assert.NotSame(a, b);
        Assert.NotSame(a.ModSkills, b.ModSkills);
    }

    [Fact]
    public void ZeroOrNegativeCatsGiveNoXp()
    {
        Assert.Equal(0, TradeExperience.Amount(0, 1, 0, 1));
        Assert.Equal(0, TradeExperience.Amount(100, 1, 0, 0));
        Assert.Equal(0, TradeExperience.Amount(100, 0, 0, 1));
    }

    [Fact]
    public void CompetenceGrowsFromNoviceToMasterPrice()
    {
        Assert.Equal(50, TradeExperience.Competence(0), 3);
        Assert.Equal(4000, TradeExperience.Competence(100), 3);
        Assert.True(TradeExperience.Competence(40) > TradeExperience.Competence(20));
        Assert.True(TradeExperience.Competence(80) > TradeExperience.Competence(40));
    }

    [Fact]
    public void CheapGoodsTeachFullyAtLowLevel()
    {
        Assert.Equal(1, TradeExperience.Effectiveness(63, 0));
        Assert.Equal(1, TradeExperience.Effectiveness(180, 0));
        Assert.Equal(180 / (float)TradeExperience.CatsPerXp, TradeExperience.Amount(180, 1, 0, 1));
    }

    [Fact]
    public void CheapGoodsLoseInfluenceAsLevelRises()
    {
        float copperLow = TradeExperience.Effectiveness(180, 20);
        float copperMid = TradeExperience.Effectiveness(180, 60);
        float copperHigh = TradeExperience.Effectiveness(180, 100);
        Assert.Equal(1, copperLow);
        Assert.True(copperMid < copperLow);
        Assert.True(copperHigh < copperMid);
        Assert.Equal(TradeExperience.MinEffectiveness, copperHigh);
    }

    [Fact]
    public void SameCatsTeachLessWhenTheUnitIsCheaper()
    {
        float copper = TradeExperience.Amount(6000, 33, 80, 1);
        float cpu = TradeExperience.Amount(6000, 1, 80, 1);
        Assert.True(copper < cpu);
        Assert.Equal(6000 / (float)TradeExperience.CatsPerXp, cpu);
    }

    [Fact]
    public void StackKeepsTheUnitPrice()
    {
        float one = TradeExperience.Amount(180, 1, 60, 1);
        float ten = TradeExperience.Amount(1800, 10, 60, 1);
        Assert.Equal(one * 10, ten, 5);
    }

    [Fact]
    public void ExpensiveGoodsKeepFullExperienceAtHighLevel()
    {
        Assert.Equal(1, TradeExperience.Effectiveness(6000, 100));
        Assert.Equal(1, TradeExperience.Effectiveness(25000, 80));
        Assert.Equal(6000 / (float)TradeExperience.CatsPerXp, TradeExperience.Amount(6000, 1, 100, 1));
    }

    [Fact]
    public void StackSaleMatchesSellingEachUnit()
    {
        var skill = new ModSkill("merchant.trading.test", "Trading", SkillColumn.Sciences) { Start = 0 };
        var stack = new CharacterStats();
        var split = new CharacterStats();

        TradeExperience.GrantSale(skill, stack, 4000, 10, 1, 1);
        for (int i = 0; i < 10; i++)
            TradeExperience.GrantSale(skill, split, 400, 1, 1, 1);

        Assert.Equal(skill.Level(split), skill.Level(stack), 5);
        Assert.True(skill.Level(stack) > 0);
        Assert.True(skill.Level(stack) < 5);
    }

    [Fact]
    public void PeopleCanGainTradingButAnimalsCannot()
    {
        var person = new CharacterCold { IsPlayer = true, Stats = new CharacterStats() };
        var animal = new CharacterCold
        {
            IsPlayer = true,
            Stats = new CharacterStats(),
            Animal = new AnimalData { StringId = "pack-beast" },
        };
        var npc = new CharacterCold { IsPlayer = false, Stats = new CharacterStats() };

        Assert.False(TradeExperience.IsAnimal(person));
        Assert.True(TradeExperience.CanGain(person));
        Assert.True(TradeExperience.IsAnimal(animal));
        Assert.False(TradeExperience.CanGain(animal));
        Assert.False(TradeExperience.CanGain(npc));
    }

    static TradeSale Sale(TradeSaleKind kind, bool buyback) =>
        new(1, kind, "copper", 2, 200,
            new TradeParty(new CharacterId(1, 1), 1, 1),
            new TradeParty(new CharacterId(2, 1), 2, 2),
            "", true, buyback);
}
