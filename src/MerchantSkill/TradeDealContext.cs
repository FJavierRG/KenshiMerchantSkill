using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Trading;

namespace MerchantSkill;

/// <summary>
/// Datos del trato en curso, antes de mover los objetos.
/// </summary>
internal static class TradeDealContext
{
    [ThreadStatic] static Frame? _current;

    internal sealed class Frame
    {
        public required World World { get; init; }
        public CharacterId Customer { get; init; }
        public CharacterId Trader { get; init; }
        public TownKey Town { get; set; }
        public bool Sell { get; init; }
        public string Record { get; set; } = "";
        public bool SourceLocked { get; set; }
        public TradeTag SourceTag { get; set; }
        public bool SourcePureTrade { get; set; }
        public int HolderFaction { get; set; } = -1;
        public long SoldUnitPrice { get; set; }
        public int BuybackRemaining { get; set; }
    }

    public static Frame? Current => _current;

    public static void Clear() => _current = null;

    public static void Begin(World world, CharacterId customer, CharacterId trader, bool sell, ItemInstance? item, TownKey? town = null)
    {
        double hours = world.GameHours;
        TradeTag tag = item is null ? default : TradeTags.Read(item, hours);
        _current = new Frame
        {
            World = world,
            Customer = customer,
            Trader = trader,
            Town = town ?? TownIdentity.FromTrader(world, trader),
            Sell = sell,
            Record = item?.Record ?? "",
            SourceLocked = item is not null && tag.LockActive(hours),
            SourceTag = tag,
            HolderFaction = TradeGoods.HolderFaction(world, customer, trader, sell, shopSquad: -1),
            SourcePureTrade = item is not null && TradeGoods.IsPureTrade(world, item, TradeGoods.HolderFaction(world, customer, trader, sell, shopSquad: -1)),
            BuybackRemaining = 0,
        };
    }

    public static void BeginFromWindow(World world, TradeWindow window, bool sell, ItemInstance item)
    {
        Begin(world, window.Customer, window.Trader, sell, item);
        if (_current is null) return;
        _current.BuybackRemaining = BuybackUnits(window, item, sell);
    }

    public static void BeginFromSeat(World world, PlayerSeat seat, bool sell, ItemInstance item)
    {
        var trade = world.SystemOf<TradeSystem>();
        if (trade is null)
        {
            Clear();
            return;
        }

        BeginFromWindow(world, trade.WindowOf(world, seat), sell, item);
    }

    /// <summary>
    /// Las unidades de recompra salen primero. Devuelve true si esta copia es solo recompra.
    /// </summary>
    public static bool ConsumeBuyback(int units)
    {
        if (_current is not { } frame || frame.BuybackRemaining <= 0) return false;
        int take = Math.Min(units, frame.BuybackRemaining);
        frame.BuybackRemaining -= take;
        return take >= units;
    }

    public static void ObservePrice(World world, in TradeDeal deal)
    {
        if (_current is not { } frame) return;
        if (deal.Item is { } item)
        {
            double hours = world.GameHours;
            frame.SourceTag = TradeTags.Read(item, hours);
            frame.SourceLocked = frame.SourceTag.LockActive(hours);
            frame.Record = item.Record;
            frame.HolderFaction = TradeGoods.HolderFaction(world, frame.Customer, frame.Trader, frame.Sell, deal.ShopSquad);
            frame.SourcePureTrade = TradeGoods.IsPureTrade(world, item, frame.HolderFaction);
        }
        if (!frame.Town.IsKnown)
            frame.Town = TownIdentity.FromShopSquad(world, deal.ShopSquad);
    }

    public static int BuybackUnits(TradeWindow window, ItemInstance item, bool sell)
    {
        if (item.Buyback is not { } receipt) return 0;
        if (!ReferenceEquals(receipt.Session, window.Session) || receipt.Sell != sell) return 0;
        return Math.Min(receipt.Units, item.Quantity);
    }
}
