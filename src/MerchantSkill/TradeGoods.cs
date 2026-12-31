using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace MerchantSkill;

/// <summary>
/// Mercancía de comercio que no está robada para quien la tiene.
/// </summary>
internal static class TradeGoods
{
    public static bool IsPureTrade(bool tradeItem, bool stolen) => tradeItem && !stolen;

    public static bool IsTradeRecord(World world, string record) =>
        TownIdentity.PopulationOf(world)?.Items.Info(record) is { TradeItem: true };

    public static bool IsPureTrade(World world, ItemInstance item, int holderFaction)
    {
        var data = TownIdentity.PopulationOf(world);
        bool tradeItem = data?.Items.Info(item.Record) is { TradeItem: true };
        bool stolen = item.IsStolenFor(holderFaction, data);
        return IsPureTrade(tradeItem, stolen);
    }

    public static int HolderFaction(World world, CharacterId customer, CharacterId trader, bool sell, int shopSquad)
    {
        if (sell) return FactionOf(world, customer);

        int shop = FactionOf(world, trader);
        if (shop >= 0) return shop;
        if (shopSquad >= 0 && world.Squads.Find(shopSquad) is { } squad) return squad.Faction;
        return -1;
    }

    static int FactionOf(World world, CharacterId id)
    {
        if (id.IsNone || !world.Characters.TryResolveNext(id, out int slot) || world.Characters.Cold(slot) is not { } cold)
            return -1;
        return cold.Faction;
    }
}
