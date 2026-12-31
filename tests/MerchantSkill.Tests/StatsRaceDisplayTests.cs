using System.Reflection;
using HarmonyLib;

namespace MerchantSkill.Tests;

public class StatsRaceDisplayTests
{
    [Fact]
    public void WorldBonusWinsOverTheRaceName()
    {
        Assert.Equal(0.15f, StatsRaceDisplay.BonusFrom(0.15f, "Shek"));
        Assert.Equal(-0.15f, StatsRaceDisplay.BonusFrom(-0.15f, "Hive Prince"));
    }

    [Fact]
    public void RaceNameFillsAMissingWorldBonus()
    {
        Assert.Equal(0.15f, StatsRaceDisplay.BonusFrom(0f, "Hive Prince"));
        Assert.Equal(-0.10f, StatsRaceDisplay.BonusFrom(0f, "Soldado Zángano del Enjambre"));
        Assert.Equal(0f, StatsRaceDisplay.BonusFrom(0f, "Skeleton"));
        Assert.Equal(0f, StatsRaceDisplay.BonusFrom(0f, null));
    }

    [Fact]
    public void DisplayMultiplierMatchesVanillaRaceScale()
    {
        Assert.Equal(1.15f, 1f + StatsRaceDisplay.BonusFrom(0.15f, null), 5);
        Assert.Equal(0.85f, 1f + StatsRaceDisplay.BonusFrom(-0.15f, null), 5);
        Assert.Equal(1f, StatsRaceDisplay.Multiplier(null));
    }

    [Fact]
    public void TradingStatKeyNeedsTheModPrefix()
    {
        Assert.False(StatsRaceDisplay.IsTradingStatKey(null));
        Assert.False(StatsRaceDisplay.IsTradingStatKey("12"));
        Assert.False(StatsRaceDisplay.IsTradingStatKey("mod:"));
        Assert.False(StatsRaceDisplay.IsTradingStatKey("mod:x"));
    }

    [Theory]
    [InlineData("Meitou.Game.Ui.StatsWindow", "AddDescriptionPanels")]
    [InlineData("Meitou.Game.Ui.StatsWindow", "FormatDescriptionBody")]
    [InlineData("Meitou.Game.Ui.Hud.MeitouStatsWindow", "DrawSkillRowCore")]
    [InlineData("Meitou.Game.Ui.Hud.MeitouStatsWindow", "TryResolveSelectedStat")]
    public void StatusBoardStillHasThePatchedMethods(string typeName, string methodName)
    {
        Type? type = Assembly.Load("MeitouClient").GetType(typeName);
        Assert.NotNull(type);
        MethodInfo? method = type.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(method);
    }

    [Fact]
    public void StatsWindowKeepsThePlayerInterface()
    {
        Type type = Assembly.Load("MeitouClient").GetType("Meitou.Game.Ui.StatsWindow")!;
        Type player = Assembly.Load("MeitouClient").GetType("Meitou.Game.PlayerInterface")!;
        Assert.Contains(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
            field => field.FieldType == player);
    }

    [Fact]
    public void StatusBoardPatchesBindToMeitou()
    {
        var harmony = new Harmony("merchant.skill.tests.stats-race");
        var logs = new List<string>();
        try
        {
            StatsRacePatches.TryApply(harmony, logs.Add);
            Assert.Empty(logs);

            Assert.NotNull(PatchOf("Meitou.Game.Ui.StatsWindow", "AddDescriptionPanels")?.Prefixes);
            Assert.NotEmpty(PatchOf("Meitou.Game.Ui.StatsWindow", "AddDescriptionPanels")!.Prefixes);
            Assert.NotEmpty(PatchOf("Meitou.Game.Ui.StatsWindow", "FormatDescriptionBody")!.Prefixes);
            Assert.NotEmpty(PatchOf("Meitou.Game.Ui.Hud.MeitouStatsWindow", "DrawSkillRowCore")!.Prefixes);
            Assert.NotEmpty(PatchOf("Meitou.Game.Ui.Hud.MeitouStatsWindow", "TryResolveSelectedStat")!.Postfixes);
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
        }
    }

    static Patches? PatchOf(string typeName, string methodName)
    {
        MethodInfo? method = Assembly.Load("MeitouClient").GetType(typeName)!
            .GetMethod(methodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        return method is null ? null : Harmony.GetPatchInfo(method);
    }
}
