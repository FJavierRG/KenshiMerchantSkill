using System.Reflection;
using HarmonyLib;
using Meitou.Game;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Simulation;

namespace MerchantSkill;

/// <summary>
/// Muestra el bonus racial de Comercio en el tablón de ESTADO con el mismo párrafo y porcentaje que las stats vanilla.
/// </summary>
/// <remarks>
/// Fricción futura: Meitou no ofrece una API para el multiplicador racial de las skills de mods.
/// Los parches entran en métodos internos de <c>StatsWindow</c> y <c>MeitouStatsWindow</c>.
/// Si una versión nueva los renombra o deja de usarlos, el bonus puede dejar de verse.
/// La experiencia de Comercio no depende de estos parches. Si fallan, el mod sigue cargando.
/// </remarks>
internal static class StatsRacePatches
{
    static readonly FieldInfo? PlayerField = typeof(StatsWindow)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        .FirstOrDefault(field => field.FieldType == typeof(PlayerInterface));

    public static void TryApply(Harmony harmony, Action<string> log)
    {
        TryPatch(harmony, log, "Meitou.Game.Ui.StatsWindow", "AddDescriptionPanels",
            prefix: nameof(AddDescriptionPanelsPrefix));
        TryPatch(harmony, log, "Meitou.Game.Ui.StatsWindow", "FormatDescriptionBody",
            prefix: nameof(FormatDescriptionBodyPrefix));
        TryPatch(harmony, log, "Meitou.Game.Ui.Hud.MeitouStatsWindow", "DrawSkillRowCore",
            prefix: nameof(DrawSkillRowCorePrefix));
        TryPatch(harmony, log, "Meitou.Game.Ui.Hud.MeitouStatsWindow", "TryResolveSelectedStat",
            postfix: nameof(TryResolveSelectedStatPostfix));
    }

    static void TryPatch(Harmony harmony, Action<string> log, string typeName, string methodName,
        string? prefix = null, string? postfix = null)
    {
        try
        {
            MethodInfo? method = AccessTools.Method(AccessTools.TypeByName(typeName), methodName);
            if (method is null)
            {
                log($"Merchant Skill: no se encontró {typeName}.{methodName}; el bonus racial de Comercio puede no verse en ESTADO.");
                return;
            }

            harmony.Patch(
                method,
                prefix: prefix is null ? null : new HarmonyMethod(typeof(StatsRacePatches), prefix),
                postfix: postfix is null ? null : new HarmonyMethod(typeof(StatsRacePatches), postfix));
        }
        catch (Exception ex)
        {
            log($"Merchant Skill: no se pudo mostrar el bonus racial de Comercio en ESTADO ({methodName}): {ex.Message}");
        }
    }

    static void AddDescriptionPanelsPrefix(StatsWindow __instance, ref float multiplier)
    {
        if (!TryTradingMultiplier(__instance, out float trading)) return;
        multiplier = trading;
    }

    static void FormatDescriptionBodyPrefix(StatsWindow __instance, ref float multiplier)
    {
        if (!TryTradingMultiplier(__instance, out float trading)) return;
        multiplier = trading;
    }

    static void DrawSkillRowCorePrefix(PlayerInterface player, string statKey, ref float raceMult)
    {
        if (!StatsRaceDisplay.IsTradingStatKey(statKey)) return;
        raceMult = StatsRaceDisplay.Multiplier(LeadOf(player));
    }

    static void TryResolveSelectedStatPostfix(
        PlayerInterface player,
        CharacterSnapshot? lead,
        ref bool __result,
        ref MeitouStatsWindow.SelectedStatInfo info)
    {
        if (!__result) return;
        if (player.StatsWindow.SelectedModSkill() is not int index || !StatsRaceDisplay.IsTrading(index)) return;
        info = info with { RaceMultiplier = StatsRaceDisplay.Multiplier(lead) };
    }

    static bool TryTradingMultiplier(StatsWindow stats, out float multiplier)
    {
        multiplier = 1f;
        if (stats.SelectedModSkill() is not int index || !StatsRaceDisplay.IsTrading(index))
            return false;

        multiplier = StatsRaceDisplay.Multiplier(LeadOf(PlayerOf(stats)));
        return true;
    }

    static PlayerInterface? PlayerOf(StatsWindow stats) =>
        PlayerField?.GetValue(stats) as PlayerInterface;

    static CharacterSnapshot? LeadOf(PlayerInterface? player) =>
        player is null ? null : player.Selected().FirstOrDefault() ?? player.Lead();
}
