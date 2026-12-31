using Meitou.Simulation.Bodies;
using Meitou.Simulation.Items;

namespace MerchantSkill;

internal static class TradePricing
{
    public static float Bonus(float level, float bonusPerLevel) =>
        Math.Max(0f, level) * Math.Max(0f, bonusPerLevel);

    public static long ApplySellBonus(long price, float level, float bonusPerLevel)
    {
        if (price <= 0) return price;
        double factor = 1.0 + Bonus(level, bonusPerLevel);
        long next = (long)Math.Truncate(price * factor + 1e-4);
        return Math.Max(0, next);
    }

    /// <summary>
    /// Durante el bloqueo, recomprar cuesta al menos lo que pagaron al venderlo.
    /// </summary>
    public static long PinnedBuyPrice(long shopPrice, long soldUnitPrice, int units)
    {
        if (soldUnitPrice <= 0 || units <= 0) return shopPrice;
        long pinned = soldUnitPrice * units;
        return Math.Max(shopPrice, pinned);
    }

    public static bool EligibleForRegionalBonus(TradeTag tag, TownKey destination, bool craftedBonus)
    {
        if (!destination.IsKnown) return false;
        return tag.Origin switch
        {
            OriginKind.Crafted => craftedBonus && IsForeignCraft(tag, destination),
            OriginKind.Purchased => tag.TownId.Length > 0
                && !string.Equals(tag.TownId, destination.InstanceId, StringComparison.Ordinal),
            _ => false,
        };
    }

    /// <summary>
    /// Mientras dura el bloqueo, esas unidades no cobran bonus ni dan experiencia en ninguna ciudad.
    /// </summary>
    public static bool CanReceiveBonus(TradeTag tag, TownKey destination, double gameHours, bool craftedBonus) =>
        !tag.LockActive(gameHours) && EligibleForRegionalBonus(tag, destination, craftedBonus);

    public static bool IsLocalSale(TradeTag tag, TownKey destination)
    {
        if (!destination.IsKnown) return false;
        if (tag.Origin is not (OriginKind.Purchased or OriginKind.Crafted)) return false;
        if (tag.TownId.Length == 0 || TownIdentity.IsCustom(tag.TownId)) return false;
        return string.Equals(tag.TownId, destination.InstanceId, StringComparison.Ordinal);
    }

    static bool IsForeignCraft(TradeTag tag, TownKey destination) =>
        tag.TownId.Length == 0
        || TownIdentity.IsCustom(tag.TownId)
        || !string.Equals(tag.TownId, destination.InstanceId, StringComparison.Ordinal);

    public static float LevelOf(ModSkill skill, CharacterStats? stats) =>
        stats is null ? skill.Start : skill.Level(stats);

    /// <summary>
    /// Nivel guardado por el multiplicador de la mochila puesta. No cambia el stat ni la experiencia.
    /// </summary>
    public static float EffectiveLevel(ModSkill skill, CharacterStats? stats, float gearMultiplier) =>
        TradeGear.Effective(LevelOf(skill, stats), gearMultiplier);
}
