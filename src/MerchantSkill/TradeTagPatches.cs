using HarmonyLib;
using Meitou.Data.World;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Trading;

namespace MerchantSkill;

/// <summary>
/// Marca las unidades antes de que el inventario las apile. El juego avisa del trato cuando ya es tarde para escribir el objeto.
/// </summary>
internal static class TradeTagPatches
{
    public static MerchantSkillSystem? System;

    public static void Apply(Harmony harmony) => harmony.PatchAll(typeof(TradeTagPatches).Assembly);

    static void Tag(ItemInstance item) => System?.ApplyTransferredTag(item);

    [HarmonyPatch(typeof(TradeSystem), "Buy", typeof(World), typeof(TradeWindow), typeof(BuyItem))]
    static class BuyPatch
    {
        static void Prefix(World world, TradeWindow w, BuyItem buy)
        {
            if (!TryStockItem(world, w, buy.Item, out var item))
            {
                TradeDealContext.Clear();
                return;
            }
            TradeDealContext.BeginFromWindow(world, w, sell: false, item);
        }

        static void Finalizer() => TradeDealContext.Clear();
    }

    [HarmonyPatch(typeof(TradeSystem), "Sell", typeof(World), typeof(TradeWindow), typeof(SellItem))]
    static class SellPatch
    {
        static void Prefix(World world, TradeWindow w, SellItem sell)
        {
            if (!TryCustomerItem(world, w, sell, out var item))
            {
                TradeDealContext.Clear();
                return;
            }
            TradeDealContext.BeginFromWindow(world, w, sell: true, item);
        }

        static void Finalizer() => TradeDealContext.Clear();
    }

    [HarmonyPatch(typeof(TradeSystem), "SellFromMachine", typeof(World), typeof(TradeWindow), typeof(SellItem), typeof(string))]
    static class SellMachinePatch
    {
        static void Prefix(World world, TradeWindow w, SellItem sell, string site)
        {
            ItemInstance? item = null;
            if (world.SystemOf<Meitou.Simulation.Production.ProductionSystem>() is { } production
                && TradeSystem.TradesAt(world, w, site) is { } machine
                && Meitou.Simulation.Production.MachineGoods.Find(machine, sell.Item, production.Items) is { } goods)
                item = goods.Item;
            if (item is null)
            {
                TradeDealContext.Begin(world, w.Customer, w.Trader, sell: true, item: null);
                return;
            }
            TradeDealContext.BeginFromWindow(world, w, sell: true, item);
        }

        static void Finalizer() => TradeDealContext.Clear();
    }

    [HarmonyPatch(typeof(TradeSystem), nameof(TradeSystem.PayHeld), typeof(World), typeof(PlayerSeat), typeof(ItemInstance), typeof(int), typeof(bool))]
    static class PayHeldPatch
    {
        static void Prefix(World world, PlayerSeat seat, ItemInstance item, bool sell) =>
            TradeDealContext.BeginFromSeat(world, seat, sell, item);
    }

    [HarmonyPatch(typeof(TradeSystem), nameof(TradeSystem.ReportHeld), typeof(World))]
    static class ReportHeldPatch
    {
        static void Postfix() => TradeDealContext.Clear();
    }

    [HarmonyPatch(typeof(TradeSystem), "PutBought", typeof(BuyItem), typeof(Inventory), typeof(ItemInstance), typeof(ItemInstance), typeof(int), typeof(TradeReceipt), typeof(CharacterCold))]
    static class PutBoughtPatch
    {
        static void Prefix(ItemInstance bought) => Tag(bought);
    }

    [HarmonyPatch(typeof(TradeSystem), "PutSold", typeof(SellItem), typeof(Inventory), typeof(ItemInstance), typeof(int))]
    static class PutSoldPatch
    {
        static void Prefix(ItemInstance sold) => Tag(sold);
    }

    [HarmonyPatch(typeof(TradeSystem), "PutBoughtBag", typeof(BuyItem), typeof(Inventory), typeof(ItemInstance), typeof(TradeReceipt), typeof(CharacterCold))]
    static class PutBoughtBagPatch
    {
        static void Postfix(ItemInstance item, int __result)
        {
            if (__result > 0) Tag(item);
        }
    }

    // Hay dos Deliver. Este es el de la venta: coloca la mercancía en la ventana del mercader.
    [HarmonyPatch(typeof(TradeSystem), "Deliver", typeof(World), typeof(TradeWindow), typeof(SellItem), typeof(Inventory), typeof(ItemInstance), typeof(int), typeof(int), typeof(int), typeof(Shop))]
    static class DeliverPatch
    {
        static void Postfix(ItemInstance item, int __result)
        {
            if (__result > 0 && item.Contents is not null) Tag(item);
        }
    }

    [HarmonyPatch(typeof(TradeSystem), nameof(TradeSystem.Place), typeof(Inventory), typeof(ItemInstance), typeof(int), typeof(bool))]
    static class PlacePatch
    {
        static void Prefix(ItemInstance copy)
        {
            if (TradeDealContext.Current is not null) Tag(copy);
        }
    }

    [HarmonyPatch(typeof(NpcTrade), nameof(NpcTrade.Buy), typeof(World), typeof(Market), typeof(int), typeof(int), typeof(TownBuilding), typeof(int), typeof(ulong))]
    static class NpcBuyPatch
    {
        static void Prefix(World world, int buyer)
        {
            if (world.Characters.Cold(buyer) is not { IsPlayer: true })
            {
                TradeDealContext.Clear();
                return;
            }

            var id = world.Characters.IdOf(buyer);
            TradeDealContext.Begin(world, id, CharacterId.None, sell: false, item: null);
        }

        static void Finalizer() => TradeDealContext.Clear();
    }

    [HarmonyPatch(typeof(HeldItems), "PutUnits")]
    static class PutUnitsPatch
    {
        static bool Prefix(HeldItems __instance, HeldItems.Placing p)
        {
            if ((!p.Buy && !p.Sell) || System is null) return true;

            var item = p.Held.Item;
            int n = HeldItems.Exchange(p, Math.Min(p.Limit, item.Quantity), all: false);
            if (n <= 0)
            {
                __instance.Refuse(p);
                return false;
            }

            var receipt = p.Trade!.PayHeld(p.World, p.Seat, item, n, p.Sell);
            var unit = HeldItems.Part(item, n);
            if (p.Buy || p.Sell) unit.Buyback = receipt;
            Tag(unit);
            __instance.Put(p.Target, unit, p.X, p.Y);
            if (ReferenceEquals(unit, item)) p.Seat.Held = null;
            else HeldItems.Undo(p, item);
            if (p.Buy || p.Sell) p.Trade!.ReportHeld(p.World);
            if (p.Changes)
            {
                HeldItemTheft.LeftLoot(p.World, p.Seat, p.Held, p.Death);
                HeldItemTheft.ReportTake(p.World, p.Seat, p.Held, n, caught: false);
            }
            __instance.Touched(p.World, p.Held, p.Target);
            return false;
        }
    }

    [HarmonyPatch(typeof(HeldItems), "Merge")]
    static class MergePatch
    {
        static bool Prefix(HeldItems __instance, HeldItems.Placing p, ItemInstance other)
        {
            if ((!p.Buy && !p.Sell) || System is null) return true;

            var item = p.Held.Item;
            int room = Math.Min(p.Limit - other.Quantity, item.Quantity);
            if (room <= 0)
            {
                HeldItems.Undo(p, item);
                return false;
            }

            int n = HeldItems.Exchange(p, room, all: false);
            if (n <= 0)
            {
                __instance.Refuse(p);
                return false;
            }

            var coming = p.Trade!.PayHeld(p.World, p.Seat, item, n, p.Sell);
            var unit = HeldItems.Part(item, n);
            Tag(unit);

            if (Inventory.SameStack(other, unit) && other.Contents is null)
            {
                InventoryCommands.Merge(other, unit, unit.Quantity, coming);
                (other.X, other.Y) = (p.X, p.Y);
            }
            else if (p.Target.Grid.FindCell(p.Target.Section, unit.Width, unit.Height, out int x, out int y))
            {
                unit.Buyback = coming;
                __instance.Put(p.Target, unit, x, y);
            }
            else
            {
                item.Quantity += unit.Quantity;
                __instance.Refuse(p);
                p.Trade!.ReportHeld(p.World);
                return false;
            }

            if (item.Quantity <= 0) p.Seat.Held = null;
            else HeldItems.Undo(p, item);
            p.Trade!.ReportHeld(p.World);
            if (p.Changes)
            {
                HeldItemTheft.LeftLoot(p.World, p.Seat, p.Held, p.Death);
                HeldItemTheft.ReportTake(p.World, p.Seat, p.Held, n, caught: false);
            }
            __instance.Touched(p.World, p.Held, p.Target);
            return false;
        }
    }

    [HarmonyPatch(typeof(HeldItems), "Swap")]
    static class SwapPatch
    {
        static void Prefix(HeldItems.Placing p)
        {
            if ((p.Buy || p.Sell) && System is not null)
                Tag(p.Held.Item);
        }
    }

    static bool TryStockItem(World world, TradeWindow w, InventoryItemToken token, out ItemInstance item)
    {
        item = null!;
        if (!world.Characters.TryResolveNext(w.Trader, out int slot) || world.Characters.Cold(slot) is not { } trader)
            return false;
        if (TradeSystem.ShopOf(world, trader) is not { } shop) return false;
        item = TradeSystem.Find(shop.Window, token)!;
        return item is not null;
    }

    static bool TryCustomerItem(World world, TradeWindow w, SellItem sell, out ItemInstance item)
    {
        item = null!;
        if (!world.Characters.TryResolveNext(w.Customer, out int slot) || world.Characters.Cold(slot)?.Inventory is not { } inventory)
            return false;
        item = TradeSystem.Find(inventory, sell.Item)!;
        return item is not null;
    }

}
