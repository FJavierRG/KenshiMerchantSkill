namespace MerchantSkill;

/// <summary>
/// Marca que queda al comprar o vender.
/// </summary>
internal static class TradeTransfer
{
    public static TradeTag AfterBuy(TradeTag current, TownKey town, double gameHours)
    {
        if (current.LockActive(gameHours)) return current;
        if (!town.IsKnown) return current;
        return new TradeTag(TradeTag.CurrentVersion, OriginKind.Purchased, town.InstanceId, 0);
    }

    public static TradeTag AfterSell(TradeTag current, TownKey town, double gameHours, int lockUntilHour, long soldUnitPrice, bool craftedBonus)
    {
        if (!town.IsKnown) return current;
        if (TradePricing.IsLocalSale(current, town))
            return new TradeTag(TradeTag.CurrentVersion, OriginKind.Unknown, "", 0);
        if (!TradePricing.EligibleForRegionalBonus(current, town, craftedBonus))
            return current;

        int until = current.LockActive(gameHours) ? current.LockUntilHour : lockUntilHour;
        var next = current.WithLock(until);
        if (soldUnitPrice > 0) next = next.WithSoldUnitPrice(soldUnitPrice);
        return next;
    }
}
