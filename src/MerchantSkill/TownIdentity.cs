using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Population;

namespace MerchantSkill;

internal readonly record struct TownKey(string InstanceId, string DisplayName)
{
    public bool IsKnown => !string.IsNullOrEmpty(InstanceId);
}

/// <summary>
/// Ciudad según el id que guarda la partida.
/// </summary>
internal static class TownIdentity
{
    public const string CustomId = "Custom";

    static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal);

    public static bool IsCustom(string townId) =>
        string.Equals(townId, CustomId, StringComparison.Ordinal);

    public static TownKey FromSiteIndex(PopulationData data, int site)
    {
        if (site < 0 || site >= data.Sites.Count) return default;
        var placed = data.Sites[site];
        if (string.IsNullOrEmpty(placed.InstanceId)) return default;
        return new TownKey(placed.InstanceId, placed.Town.ShownName());
    }

    public static TownKey FromSquad(World world, int squadId)
    {
        if (squadId < 0) return default;
        if (world.Squads.Find(squadId) is not { } squad) return default;
        return FromSquad(world, squad);
    }

    public static TownKey FromSquad(World world, Squad squad)
    {
        var data = PopulationOf(world);
        if (data is null) return default;
        if (squad.Town >= 0) return FromSiteIndex(data, squad.Town);
        return default;
    }

    public static TownKey FromTrader(World world, CharacterId trader)
    {
        if (!world.Characters.TryResolveNext(trader, out int slot) || world.Characters.Cold(slot) is not { } cold)
            return default;
        return FromSquad(world, cold.SquadId);
    }

    public static TownKey FromShopSquad(World world, int shopSquad) => FromSquad(world, shopSquad);

    /// <summary>
    /// Ciudad donde se fabricó. Si fue en tu asentamiento o fuera de una ciudad, devuelve Custom.
    /// </summary>
    public static string FromCrafter(World world, CharacterId crafter)
    {
        if (!world.Characters.TryResolveNext(crafter, out int slot)) return CustomId;

        var position = world.Characters.Next[slot].Position;
        foreach (var town in world.Buildings.Towns)
        {
            if (town.Twin) continue;
            float dx = position.X - town.Position.X, dz = position.Z - town.Position.Z;
            if (dx * dx + dz * dz <= town.Radius * town.Radius) return CustomId;
        }

        var data = PopulationOf(world);
        if (data is null) return CustomId;
        int site = data.TownAt(position);
        if (site < 0 || site >= data.Sites.Count) return CustomId;

        var placed = data.Sites[site];
        if (placed.Town.Type is TownType.Town or TownType.Village && placed.InstanceId.Length > 0)
            return placed.InstanceId;
        return CustomId;
    }

    public static string DisplayName(World world, string instanceId)
    {
        var data = PopulationOf(world);
        if (data is null || instanceId.Length == 0) return instanceId;
        foreach (var site in data.Sites)
        {
            if (string.Equals(site.InstanceId, instanceId, StringComparison.Ordinal))
                return site.Town.ShownName();
        }
        return instanceId;
    }

    public static string CachedDisplayName(string instanceId) =>
        IsCustom(instanceId) ? CustomId
        : instanceId.Length > 0 && Names.TryGetValue(instanceId, out var name) ? name : instanceId;

    public static void RememberNames(World world)
    {
        var data = PopulationOf(world);
        if (data is null) return;
        Names.Clear();
        foreach (var site in data.Sites)
        {
            if (site.InstanceId.Length == 0) continue;
            Names[site.InstanceId] = site.Town.ShownName();
        }
    }

    public static PopulationData? PopulationOf(World world) =>
        world.SystemOf<PopulationSystem>()?.Data;
}
