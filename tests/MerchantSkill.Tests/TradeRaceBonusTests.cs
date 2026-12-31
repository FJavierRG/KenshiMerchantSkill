using Meitou.Data.Gameplay.Bodies;

namespace MerchantSkill.Tests;

public class TradeRaceBonusTests
{
    [Theory]
    [InlineData("5346-stick_people.mod", "Hive Prince", 0.15f)]
    [InlineData("18019-gamedata.base", "Scorchlander", 0.10f)]
    [InlineData("17-gamedata.quack", "Greenlander", 0.05f)]
    [InlineData("17946-stick_people.mod", "Skeleton", 0f)]
    [InlineData("18960-gamedata.base", "Hive Worker Drone", -0.05f)]
    [InlineData("18961-gamedata.base", "Hive Soldier Drone", -0.10f)]
    [InlineData("5276-chareditor.mod", "Shek", -0.15f)]
    public void KnownSubracesMatchTheTable(string id, string name, float expected)
    {
        var race = new RaceData { StringId = id, Name = name };
        Assert.Equal(expected, TradeRaceBonus.Bonus(race));
        Assert.Equal(1f + expected, TradeRaceBonus.XpMultiplier(race));
    }

    [Theory]
    [InlineData("57770-Newwworld.mod", "Hive Prince South Hive")]
    [InlineData("18915-small_changes_otto.mod", "Deadhive Prince")]
    [InlineData("42028-rebirth.mod", "Fog Prince")]
    [InlineData("57772-Newwworld.mod", "Hive Worker Drone South Hive")]
    [InlineData("42027-rebirth.mod", "Deadhive Worker")]
    [InlineData("41587-rebirth.mod", "Fogman")]
    [InlineData("57771-Newwworld.mod", "Hive Soldier Drone South Hive")]
    [InlineData("42031-rebirth.mod", "Deadhive Soldier")]
    [InlineData("42035-rebirth.mod", "Fog Heavy")]
    public void UnplayableHiveCastesHaveNoBonus(string id, string name)
    {
        Assert.Equal(0f, TradeRaceBonus.Bonus(id, name));
    }

    [Fact]
    public void SpanishAndEnglishNamesResolveWithoutAnId()
    {
        Assert.Equal(0.15f, TradeRaceBonus.Bonus(null, "Príncipe de la Colmena"));
        Assert.Equal(0.15f, TradeRaceBonus.Bonus(null, "Príncipe del Enjambre"));
        Assert.Equal(-0.05f, TradeRaceBonus.Bonus(null, "Zángano obrero"));
        Assert.Equal(-0.10f, TradeRaceBonus.Bonus(null, "Soldado Zángano del Enjambre"));
        Assert.Equal(0.05f, TradeRaceBonus.Bonus(null, "Verdenés"));
        Assert.Equal(0f, TradeRaceBonus.Bonus(null, "Esqueleto"));
        Assert.Equal(-0.15f, TradeRaceBonus.Bonus(null, "Shek"));
    }

    [Fact]
    public void UnknownRaceHasNoBonus()
    {
        Assert.Equal(0f, TradeRaceBonus.Bonus((RaceData?)null));
        Assert.Equal(0f, TradeRaceBonus.Bonus("unknown-race", "Unknown"));
        Assert.Equal(1f, TradeRaceBonus.XpMultiplier(null));
    }

    [Fact]
    public void ExperienceScalesWithTheRaceMultiplier()
    {
        var prince = new RaceData { StringId = "5346-stick_people.mod", Name = "Hive Prince" };
        var shek = new RaceData { StringId = "5276-chareditor.mod", Name = "Shek" };
        Assert.Equal(11.5f, TradeRaceBonus.Apply(10f, prince), 5);
        Assert.Equal(8.5f, TradeRaceBonus.Apply(10f, shek), 5);
        Assert.Equal(0f, TradeRaceBonus.Apply(0f, prince));
    }

    [Fact]
    public void FormatUsesSignedPercent()
    {
        Assert.Equal("+15%", TradeRaceBonus.Format(0.15f));
        Assert.Equal("-10%", TradeRaceBonus.Format(-0.10f));
        Assert.Equal("0%", TradeRaceBonus.Format(0f));
    }

    [Fact]
    public void EditorLineFollowsVanillaGoodThenBadOrder()
    {
        (string Label, string Value, bool Good)[] vanilla =
        [
            ("Science", "+20%", true),
            ("Labouring", "-20%", false),
        ];

        var prince = TradeRaceBonus.WithEditorLine(vanilla, 0.15f, "Trading");
        Assert.Equal(["Science", "Trading", "Labouring"], prince.Select(line => line.Label));
        Assert.Equal("+15%", prince[1].Value);
        Assert.True(prince[1].Good);

        var shek = TradeRaceBonus.WithEditorLine(vanilla, -0.15f, "Trading");
        Assert.Equal(["Science", "Labouring", "Trading"], shek.Select(line => line.Label));
        Assert.Equal("-15%", shek[2].Value);
        Assert.False(shek[2].Good);
    }

    [Fact]
    public void EditorHidesAZeroRaceBonus()
    {
        (string Label, string Value, bool Good)[] vanilla = [("Science", "+20%", true)];
        var lines = TradeRaceBonus.WithEditorLine(vanilla, 0f, "Trading");
        Assert.Same(vanilla, lines);
    }
}
