using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Trading;

namespace MerchantSkill;

internal static class TradeExperience
{
    public const float MaxLevel = 100f;
    public const double DefaultNovicePrice = 50.0;
    public const double DefaultMasterPrice = 4000.0;
    public const float MinEffectiveness = 0.05f;
    const float MaxGainChunk = 20f;
    internal const double CatsPerXp = 1000.0;

    public static bool IsBuyback(in TradeSale sale) => sale.Buyback;

    public static bool IsPlayerTrade(in TradeSale sale) =>
        sale.Kind is TradeSaleKind.WindowBuy or TradeSaleKind.WindowSell or TradeSaleKind.Shopping;

    public static CharacterId TraderCharacter(in TradeSale sale) => sale.Kind switch
    {
        TradeSaleKind.WindowBuy => sale.Buyer.Character,
        TradeSaleKind.WindowSell => sale.Seller.Character,
        TradeSaleKind.Shopping => sale.Buyer.Character,
        _ => CharacterId.None,
    };

    public static bool CountsAsPurchase(in TradeSale sale) =>
        sale.Kind is TradeSaleKind.WindowBuy || (sale.Kind is TradeSaleKind.Shopping && !sale.Buyer.Character.IsNone);

    public static bool CountsAsSale(in TradeSale sale) => sale.Kind is TradeSaleKind.WindowSell;

    /// <summary>
    /// Un animal de carga vende a precio sin bonus de Comercio y no gana experiencia.
    /// </summary>
    public static bool IsAnimal(CharacterCold cold) =>
        cold.Animal is not null
        || cold.Fighter is { IsAnimal: true }
        || cold.Appearance?.Animal is not null;

    /// <summary>
    /// Solo una persona del jugador con estadísticas puede ganar Comercio.
    /// </summary>
    public static bool CanGain(CharacterCold cold) =>
        cold.IsPlayer && cold.Stats is not null && !IsAnimal(cold);

    public static long PreBonusValue(long paid, bool soldWithBonus, float level, float bonusPerLevel)
    {
        if (!soldWithBonus || paid <= 0) return paid;
        double factor = 1.0 + TradePricing.Bonus(level, bonusPerLevel);
        if (factor <= 1.0) return paid;
        return Math.Max(0, (long)Math.Truncate(paid / factor));
    }

    /// <summary>
    /// Precio a partir del cual una venta da experiencia completa en este nivel.
    /// </summary>
    public static double Competence(float level, double novicePrice = DefaultNovicePrice, double masterPrice = DefaultMasterPrice)
    {
        double novice = Math.Max(1.0, novicePrice);
        double master = Math.Max(novice, masterPrice);
        double t = Math.Clamp(level, 0f, MaxLevel) / MaxLevel;
        return novice * Math.Pow(master / novice, t);
    }

    /// <summary>
    /// Parte de la experiencia que da una unidad. Si vale menos que el precio de este nivel, baja, hasta un mínimo.
    /// </summary>
    public static float Effectiveness(double unitPrice, float level,
        double novicePrice = DefaultNovicePrice, double masterPrice = DefaultMasterPrice)
    {
        if (unitPrice <= 0 || double.IsNaN(unitPrice)) return 0;
        double competence = Competence(level, novicePrice, masterPrice);
        if (competence <= 0) return 1;
        double ratio = unitPrice / competence;
        if (ratio >= 1.0) return 1;
        return (float)Math.Max(MinEffectiveness, ratio);
    }

    public static float Amount(long cats, int units, float level, float multiplier,
        double novicePrice = DefaultNovicePrice, double masterPrice = DefaultMasterPrice)
    {
        if (cats <= 0 || units <= 0 || multiplier <= 0) return 0;
        return AmountFromUnit((double)cats / units, level, multiplier, novicePrice, masterPrice) * units;
    }

    /// <summary>
    /// Entrega la experiencia de una venta unidad a unidad, recalculando el nivel tras cada una.
    /// Así un bloque enseña lo mismo que vender esas unidades de una en una.
    /// </summary>
    public static float GrantSale(ModSkill skill, CharacterStats stats, long cats, int units, float multiplier,
        float raceMultiplier, double novicePrice = DefaultNovicePrice, double masterPrice = DefaultMasterPrice)
    {
        if (cats <= 0 || units <= 0 || multiplier <= 0 || raceMultiplier <= 0) return 0;

        double unitPrice = (double)cats / units;
        float total = 0;
        for (int i = 0; i < units; i++)
        {
            float level = skill.Level(stats);
            float amount = AmountFromUnit(unitPrice, level, multiplier, novicePrice, masterPrice) * raceMultiplier;
            if (amount <= 0) continue;
            Grant(skill, stats, amount);
            total += amount;
            if (skill.Level(stats) >= MaxLevel) break;
        }

        return total;
    }

    public static void Grant(ModSkill skill, CharacterStats stats, float amount)
    {
        if (amount <= 0 || float.IsNaN(amount)) return;
        float left = amount;
        while (left > 0)
        {
            float chunk = Math.Min(MaxGainChunk, left);
            if (chunk <= 0) break;
            skill.Gain(stats, chunk);
            left -= chunk;
            if (skill.Level(stats) >= MaxLevel)
            {
                skill.Set(stats, MaxLevel);
                return;
            }
        }

        if (skill.Level(stats) > MaxLevel) skill.Set(stats, MaxLevel);
    }

    static float AmountFromUnit(double unitPrice, float level, float multiplier,
        double novicePrice, double masterPrice)
    {
        if (unitPrice <= 0 || multiplier <= 0) return 0;
        float effectiveness = Effectiveness(unitPrice, level, novicePrice, masterPrice);
        return (float)(unitPrice / CatsPerXp * effectiveness * multiplier);
    }
}
