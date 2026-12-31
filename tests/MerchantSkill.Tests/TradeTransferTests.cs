namespace MerchantSkill.Tests;

public class TradeTransferTests
{
    static readonly TownKey Squin = new("squin", "Squin");
    static readonly TownKey Heng = new("heng", "Heng");

    [Fact]
    public void BuyTagsTheShopTownWithoutLock()
    {
        var next = TradeTransfer.AfterBuy(default, Squin, 10);
        Assert.Equal(OriginKind.Purchased, next.Origin);
        Assert.Equal("squin", next.TownId);
        Assert.Equal(0, next.LockUntilHour);
    }

    [Fact]
    public void LockedBuyKeepsOrigin()
    {
        var current = new TradeTag(1, OriginKind.Purchased, "squin", 40, 1100);
        var next = TradeTransfer.AfterBuy(current, Heng, 10);
        Assert.Equal(current, next);
    }

    [Fact]
    public void UnlockedBuyRetagsToCurrentTown()
    {
        var current = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        var next = TradeTransfer.AfterBuy(current, Heng, 50);
        Assert.Equal("heng", next.TownId);
        Assert.Equal(0, next.LockUntilHour);
    }

    [Fact]
    public void LocalSaleClearsTheTag()
    {
        var current = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        var next = TradeTransfer.AfterSell(current, Squin, 10, 58, 80, craftedBonus: true);
        Assert.Equal("", TradeTags.Format(next));
    }

    [Fact]
    public void ForeignSaleKeepsOriginAndLocks()
    {
        var current = new TradeTag(1, OriginKind.Purchased, "squin", 0);
        var next = TradeTransfer.AfterSell(current, Heng, 10, 58, 1200, craftedBonus: true);
        Assert.Equal(OriginKind.Purchased, next.Origin);
        Assert.Equal("squin", next.TownId);
        Assert.Equal(58, next.LockUntilHour);
        Assert.Equal(1200, next.SoldUnitPrice);
    }

    [Fact]
    public void LockedForeignResaleKeepsTheSameLock()
    {
        var current = new TradeTag(1, OriginKind.Purchased, "squin", 58, 1200);
        var next = TradeTransfer.AfterSell(current, Heng, 20, 80, 900, craftedBonus: true);
        Assert.Equal(58, next.LockUntilHour);
        Assert.Equal("squin", next.TownId);
        Assert.Equal(900, next.SoldUnitPrice);
    }

    [Fact]
    public void CustomCraftSoldInTownLocks()
    {
        var current = new TradeTag(1, OriginKind.Crafted, TownIdentity.CustomId, 0);
        var next = TradeTransfer.AfterSell(current, Heng, 10, 58, 500, craftedBonus: true);
        Assert.Equal(OriginKind.Crafted, next.Origin);
        Assert.Equal(TownIdentity.CustomId, next.TownId);
        Assert.Equal(58, next.LockUntilHour);
    }

    [Fact]
    public void UnknownOriginSaleStaysVanilla()
    {
        var next = TradeTransfer.AfterSell(default, Heng, 10, 58, 80, craftedBonus: true);
        Assert.Equal(OriginKind.Unknown, next.Origin);
        Assert.Equal(0, next.LockUntilHour);
    }
}
