using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace MerchantSkill;

/// <summary>
/// Multiplicador racial de Comercio para el tablón de ESTADO. El juego espera 1 + bonus, igual que las stats vanilla.
/// </summary>
internal static class StatsRaceDisplay
{
    public static bool IsTrading(int index)
    {
        var skills = ModSkills.All;
        return (uint)index < (uint)skills.Count
            && string.Equals(skills[index].Id, MerchantSkillMod.SkillId, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsTradingStatKey(string? statKey)
    {
        const string prefix = "mod:";
        return statKey is not null
            && statKey.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(statKey.AsSpan(prefix.Length), out int index)
            && IsTrading(index);
    }

    public static float Multiplier(CharacterSnapshot? lead) =>
        lead is null ? 1f : 1f + BonusOf(lead);

    public static float BonusOf(CharacterSnapshot lead) =>
        BonusFrom(MerchantSkillRuntime.RaceBonus(lead.Id), lead.Hud?.RaceName);

    /// <summary>
    /// Prefiere el bonus del mundo (id de raza). Si no hay dato, usa el nombre visible de la raza.
    /// </summary>
    public static float BonusFrom(float worldBonus, string? raceName)
    {
        if (Math.Abs(worldBonus) > 0.0001f) return worldBonus;
        return TradeRaceBonus.Bonus(null, raceName);
    }
}
