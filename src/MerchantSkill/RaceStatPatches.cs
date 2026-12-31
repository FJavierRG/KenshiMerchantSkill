using System.Reflection;
using HarmonyLib;
using Meitou.Data;

namespace MerchantSkill;

/// <summary>
/// Añade Comercio a la tabla de estadísticas por raza del creador de personajes.
/// </summary>
/// <remarks>
/// Fricción futura: Meitou no ofrece una API para esa tabla. El parche entra en
/// <c>Meitou.Game.Editor.EditorRaceStats.RaceStatLines</c>, un método interno.
/// Si una versión nueva lo renombra, cambia la firma o deja de usarlo, la línea
/// de Comercio puede desaparecer del creador. El bonus de experiencia seguiría
/// aplicándose. El parche se aplica aparte y, si falla, el mod sigue cargando.
/// </remarks>
internal static class RaceStatPatches
{
    public static Func<string> SkillLabel { get; set; } = () => "Trading";

    public static void TryApply(Harmony harmony, Action<string> log)
    {
        try
        {
            MethodInfo? method = AccessTools.Method(
                AccessTools.TypeByName("Meitou.Game.Editor.EditorRaceStats"),
                "RaceStatLines");
            if (method is null)
            {
                log("Merchant Skill: no se encontró EditorRaceStats.RaceStatLines; Comercio no saldrá en la tabla de raza del creador.");
                return;
            }

            harmony.Patch(method, postfix: new HarmonyMethod(typeof(RaceStatPatches), nameof(Postfix)));
        }
        catch (Exception ex)
        {
            log("Merchant Skill: no se pudo añadir Comercio a la tabla de raza del creador: " + ex.Message);
        }
    }

    static void Postfix(GameRecord race, ref IReadOnlyList<(string, string, bool)> __result)
    {
        float bonus = TradeRaceBonus.Bonus(race.StringId, race.Name);
        __result = TradeRaceBonus.WithEditorLine(__result, bonus, SkillLabel());
    }
}
