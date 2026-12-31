using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Trading;

namespace MerchantSkill;

/// <summary>
/// Meitou solo apila si las marcas coinciden. Aquí se mira el origen y si el objeto ya se vendió.
/// En un trato se usa la marca que tendrá después de comprar o vender.
/// </summary>
internal static class TradeStackPatches
{
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.SameStack))]
    static class SameStackPatch
    {
        static bool Prefix(ItemInstance a, ItemInstance b, bool ignoreDeath, ref bool __result)
        {
            __result = a.Record == b.Record && a.MaterialId == b.MaterialId
                && a.CompanyId == b.CompanyId && TradeTags.SameStackingTags(a, b) && a.Mark == b.Mark
                && (ignoreDeath ? !a.Death : a.Death == b.Death);
            return false;
        }
    }

    [HarmonyPatch(typeof(InventoryCommands), nameof(InventoryCommands.Stackable))]
    static class StackablePatch
    {
        static bool Prefix(ItemInstance a, ItemInstance b, ref bool __result)
        {
            if (InventoryCommands.NeverStacks(a.Type) || a.Record != b.Record || a.MaterialId != b.MaterialId
                || a.CompanyId != b.CompanyId || a.Mark != b.Mark || a.Death != b.Death
                || a.Contents is not null || b.Contents is not null)
            {
                __result = false;
                return false;
            }

            string left = TradeTagPatches.System?.PreviewTransferredStackingTags(a) ?? TradeTags.StackingTags(a.Tags);
            string right = TradeTags.StackingTags(b.Tags);
            __result = left == right;
            return false;
        }
    }

    [HarmonyPatch(typeof(InventoryCommands), nameof(InventoryCommands.Merge), typeof(ItemInstance), typeof(ItemInstance), typeof(int), typeof(TradeReceipt))]
    static class MergeUnifyPatch
    {
        static void Postfix(ItemInstance into, ItemInstance from) => TradeTags.UnifyMerged(into, from);
    }

    [HarmonyPatch(typeof(HeldItems), "Place", typeof(World), typeof(PlayerSeat), typeof(PlaceHeld))]
    static class HeldPlacePatch
    {
        static void Prefix(World world, PlayerSeat seat, PlaceHeld place)
        {
            if (TradeTagPatches.System is null || seat.Held is not { } held) return;

            bool buy = held.From.Holder == ItemHolder.Stock && place.Into.Holder != ItemHolder.Stock;
            bool sell = held.From.Holder != ItemHolder.Stock && place.Into.Holder == ItemHolder.Stock;
            if (!buy && !sell)
            {
                TradeDealContext.Clear();
                return;
            }

            TradeDealContext.BeginFromSeat(world, seat, sell, held.Item);
        }

        static void Finalizer() => TradeDealContext.Clear();
    }
}
