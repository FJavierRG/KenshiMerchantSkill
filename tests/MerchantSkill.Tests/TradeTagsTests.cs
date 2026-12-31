using Meitou.Simulation.Items;

namespace MerchantSkill.Tests;

public class TradeTagsTests
{
    [Fact]
    public void ParseAndFormatPurchasedLock()
    {
        Assert.True(TradeTags.TryParse("v1|p|9-squin-INGAME|h48", out var tag));
        Assert.Equal(OriginKind.Purchased, tag.Origin);
        Assert.Equal("9-squin-INGAME", tag.TownId);
        Assert.Equal(48, tag.LockUntilHour);
        Assert.Equal("v1|p|9-squin-INGAME|h48", TradeTags.Format(tag));
    }

    [Fact]
    public void UnknownWithoutLockWritesEmpty()
    {
        var tag = new TradeTag(1, OriginKind.Unknown, "", 0);
        Assert.Equal("", TradeTags.Format(tag));
    }

    [Fact]
    public void BucketExpiryRoundsUp()
    {
        Assert.Equal(25, TradeTags.BucketExpiry(0.1, 24, 1));
        Assert.Equal(48, TradeTags.BucketExpiry(24.0, 24, 1));
        Assert.Equal(26, TradeTags.BucketExpiry(1.2, 24, 2));
    }

    [Fact]
    public void ExpiredLockKeepsOrigin()
    {
        var item = new ItemInstance { Record = "copper" };
        TradeTags.Write(item, new TradeTag(1, OriginKind.Purchased, "squin", 10));
        Assert.True(TradeTags.ClearExpiredLock(item, 10));
        var tag = TradeTags.Read(item, 10);
        Assert.Equal(OriginKind.Purchased, tag.Origin);
        Assert.Equal("squin", tag.TownId);
        Assert.Equal(0, tag.LockUntilHour);
        Assert.False(tag.LockActive(10));
    }

    [Fact]
    public void ActiveLockBlocksExperienceWindow()
    {
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 30);
        Assert.True(tag.LockActive(29.9));
        Assert.False(tag.LockActive(30));
    }

    [Fact]
    public void OtherModTagsSurviveWrite()
    {
        var item = new ItemInstance { Record = "copper" };
        item.SetTag("other.mod", "keep-me");
        TradeTags.Write(item, new TradeTag(1, OriginKind.Crafted, TownIdentity.CustomId, 12));
        Assert.Equal("keep-me", item.TagOf("other.mod"));
        Assert.Equal("v1|c|Custom|h12", item.TagOf(TradeTags.ModId));
    }

    [Fact]
    public void SplitCopiesTags()
    {
        var item = new ItemInstance { Record = "copper" };
        item.Quantity = 10;
        TradeTags.Write(item, new TradeTag(1, OriginKind.Purchased, "heng", 40));
        var part = item.WithQuantity(3);
        Assert.Equal(item.Tags, part.Tags);
    }

    [Fact]
    public void DifferentTownsDoNotShareTags()
    {
        var a = new ItemInstance { Record = "copper" };
        var b = new ItemInstance { Record = "copper" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 0));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "heng", 0));
        Assert.NotEqual(a.Tags, b.Tags);
    }

    [Fact]
    public void LockedAndUnlockedDoNotShareTags()
    {
        var a = new ItemInstance { Record = "copper" };
        var b = new ItemInstance { Record = "copper" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 20));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "squin", 0));
        Assert.NotEqual(a.Tags, b.Tags);
        Assert.False(TradeTags.SameStackingTags(a, b));
    }

    [Fact]
    public void SameOriginAndExpiryShareTags()
    {
        var a = new ItemInstance { Record = "copper" };
        var b = new ItemInstance { Record = "copper" };
        var tag = new TradeTag(1, OriginKind.Purchased, "squin", 20);
        TradeTags.Write(a, tag);
        TradeTags.Write(b, tag);
        Assert.Equal(a.Tags, b.Tags);
    }

    [Fact]
    public void RenewLockUpdatesExpiry()
    {
        var item = new ItemInstance { Record = "copper" };
        TradeTags.Write(item, new TradeTag(1, OriginKind.Purchased, "squin", 10));
        var next = TradeTags.Read(item, 11).WithLock(40);
        TradeTags.Write(item, next);
        Assert.Equal(40, TradeTags.Read(item, 11).LockUntilHour);
        Assert.Equal("squin", TradeTags.Read(item, 11).TownId);
    }

    [Fact]
    public void SoldPriceSurvivesLockAndClearsWhenExpired()
    {
        Assert.True(TradeTags.TryParse("v1|p|squin|h48|c1100", out var tag));
        Assert.Equal(1100, tag.SoldUnitPrice);
        Assert.Equal("v1|p|squin|h48|c1100", TradeTags.Format(tag));

        var item = new ItemInstance { Record = "cotton" };
        TradeTags.Write(item, tag);
        Assert.True(TradeTags.ClearExpiredLock(item, 48));
        var cleared = TradeTags.Read(item, 48);
        Assert.Equal(0, cleared.SoldUnitPrice);
        Assert.Equal("v1|p|squin", TradeTags.Format(cleared));
    }

    [Fact]
    public void CraftedTownSurvivesFormat()
    {
        var tag = new TradeTag(1, OriginKind.Crafted, "squin", 0);
        Assert.Equal("v1|c|squin", TradeTags.Format(tag));
        Assert.True(TradeTags.TryParse("v1|c|squin", out var parsed));
        Assert.Equal("squin", parsed.TownId);
        Assert.Equal(OriginKind.Crafted, parsed.Origin);
    }

    [Fact]
    public void DifferentSalePricesDoNotShareTags()
    {
        var a = new ItemInstance { Record = "cotton" };
        var b = new ItemInstance { Record = "cotton" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 48, 1100));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "squin", 48, 1050));
        Assert.NotEqual(a.Tags, b.Tags);
        Assert.True(TradeTags.SameStackingTags(a, b));
    }

    [Fact]
    public void DifferentLockHoursShareStackingTags()
    {
        var a = new ItemInstance { Record = "cotton" };
        var b = new ItemInstance { Record = "cotton" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 84, 31));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "squin", 85, 31));
        Assert.True(TradeTags.SameStackingTags(a, b));
        Assert.Equal("v1|p|squin", TradeTags.FormatOrigin(TradeTags.Read(a)));
        Assert.Equal("v1|p|squin|t", TradeTags.FormatStacking(TradeTags.Read(a)));
    }

    [Fact]
    public void UnlockedSameOriginShareStackingTags()
    {
        var a = new ItemInstance { Record = "cotton" };
        var b = new ItemInstance { Record = "cotton" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 0));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "squin", 0));
        Assert.True(TradeTags.SameStackingTags(a, b));
        Assert.Equal("v1|p|squin", TradeTags.FormatStacking(TradeTags.Read(a)));
    }

    [Fact]
    public void TradedAndUntradedSameOriginDoNotShareStackingTags()
    {
        var pending = new ItemInstance { Record = "cotton" };
        var traded = new ItemInstance { Record = "cotton" };
        TradeTags.Write(pending, new TradeTag(1, OriginKind.Purchased, "bark", 0));
        TradeTags.Write(traded, new TradeTag(1, OriginKind.Purchased, "bark", 48, 1100));
        Assert.False(TradeTags.SameStackingTags(pending, traded));
    }

    [Fact]
    public void MergeDoesNotSpreadLockOntoUntradedStack()
    {
        var pending = new ItemInstance { Record = "cotton" };
        var traded = new ItemInstance { Record = "cotton" };
        TradeTags.Write(pending, new TradeTag(1, OriginKind.Purchased, "bark", 0));
        TradeTags.Write(traded, new TradeTag(1, OriginKind.Purchased, "bark", 48, 1100));
        TradeTags.UnifyMerged(pending, traded);
        var tag = TradeTags.Read(pending);
        Assert.Equal(0, tag.LockUntilHour);
        Assert.Equal(0, tag.SoldUnitPrice);
        Assert.Equal("bark", tag.TownId);
    }

    [Fact]
    public void DifferentTownsDoNotShareStackingTags()
    {
        var a = new ItemInstance { Record = "cotton" };
        var b = new ItemInstance { Record = "cotton" };
        TradeTags.Write(a, new TradeTag(1, OriginKind.Purchased, "squin", 48, 31));
        TradeTags.Write(b, new TradeTag(1, OriginKind.Purchased, "heng", 48, 31));
        Assert.False(TradeTags.SameStackingTags(a, b));
    }

    [Fact]
    public void MergeKeepsLongerLockAndHigherSoldPrice()
    {
        var into = new ItemInstance { Record = "cotton" };
        var from = new ItemInstance { Record = "cotton" };
        TradeTags.Write(into, new TradeTag(1, OriginKind.Purchased, "squin", 84, 31));
        TradeTags.Write(from, new TradeTag(1, OriginKind.Purchased, "squin", 85, 40));
        TradeTags.UnifyMerged(into, from);
        var tag = TradeTags.Read(into);
        Assert.Equal(85, tag.LockUntilHour);
        Assert.Equal(40, tag.SoldUnitPrice);
        Assert.Equal("squin", tag.TownId);
    }
}
