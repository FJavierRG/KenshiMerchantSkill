using System.Collections.Concurrent;

namespace MerchantSkill;

/// <summary>
/// Copia de solo lectura para los tooltips. La interfaz no puede leer el mundo directamente.
/// </summary>
internal static class MerchantSkillRuntime
{
    static readonly ConcurrentDictionary<UnitSellKey, UnitSellQuote> UnitSells = new();
    static MerchantSkillSystem? _system;

    public static void Bind(MerchantSkillSystem system) => _system = system;

    public static MerchantSkillSettings? Settings => _system?.Settings;

    public static double GameHours => _system?.GameHours ?? 0;

    public static bool IsTradeRecord(string record) => _system?.IsTradeRecord(record) ?? false;

    public static float RaceBonus(Meitou.Simulation.CharacterId id) => _system?.RaceBonus(id) ?? 0f;

    public static void ClearUnitSells() => UnitSells.Clear();

    public static void RememberUnitSell(string record, string tags, int level, float quality, long basePrice, long tick) =>
        UnitSells[new UnitSellKey(record, tags ?? "", level, quality)] = new UnitSellQuote(basePrice, tick);

    public static void ForgetUnitSell(string record, string tags, int level, float quality) =>
        UnitSells.TryRemove(new UnitSellKey(record, tags ?? "", level, quality), out _);

    public static bool TryUnitSellBase(string record, string tags, int level, float quality, long tick, out long basePrice)
    {
        basePrice = 0;
        if (!UnitSells.TryGetValue(new UnitSellKey(record, tags ?? "", level, quality), out var quote))
            return false;
        if (tick > 0 && quote.Tick > 0 && Math.Abs(tick - quote.Tick) > 2)
            return false;
        basePrice = quote.BasePrice;
        return true;
    }
}

internal readonly record struct UnitSellKey(string Record, string Tags, int Level, float Quality);

internal readonly record struct UnitSellQuote(long BasePrice, long Tick);
