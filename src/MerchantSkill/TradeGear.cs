using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace MerchantSkill;

/// <summary>
/// Multiplicador de Comercio del equipo puesto. Usa el mismo campo flotante que el juego
/// ya lee en mochilas y armaduras (`stealth mult`, `dexterity mult`): un `* mult` en el registro.
/// Varias piezas se multiplican entre sí, como el resto de factores de equipo.
/// </summary>
internal static class TradeGear
{
    public const string Field = "trading mult";

    /// <summary>
    /// Nombres base de las mochilas mercantiles y su multiplicador.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, float> Packs = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
    {
        ["Wooden Backpack"] = 1.10f,
        ["Trader's Wooden Backpack"] = 1.15f,
        ["Traders Backpack Medium"] = 1.15f,
        ["Traders Backpack Large"] = 1.20f,
        ["Shopkeeper goods bag"] = 1.20f,
        ["Shopkeepers Backpack"] = 1.20f,
    };

    /// <summary>
    /// Nombres base de la ropa y armadura civil de la lista. Solo coincidencia exacta: no se inventan piezas ni variantes.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, float> Clothes = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
    {
        ["Trader's Leathers"] = 1.20f,
        ["Noble's Robe"] = 1.15f,
        ["Noble's Trousers"] = 1.05f,
        ["Cargopants"] = 1.05f,
        ["Cargopants (colored)"] = 1.05f,
        ["Monk Pants"] = 1.05f,
        ["Cap"] = 1.05f,
        ["Square Goggles"] = 1.05f,
        ["Wool Hat"] = 1.05f,
        ["Straw Hat"] = 1.05f,
        ["Sandogasa"] = 1.05f,
        ["Cloth Shirt"] = 1.05f,
        ["Black Cloth Shirt"] = 1.05f,
        ["Turtleneck"] = 1.05f,
        ["Dyed Turtleneck"] = 1.05f,
        ["White Vest"] = 1.05f,
        ["Leather Hive Vest"] = 1.05f,
        ["Drifter's Boots"] = 1.05f,
    };

    static readonly Dictionary<string, float> ByRecord = new(StringComparer.Ordinal);
    static readonly HashSet<string> Containers = new(StringComparer.Ordinal);
    static readonly Dictionary<CharacterId, float> ByCharacter = [];

    public static bool TryListed(string? baseName, out float multiplier)
    {
        if (baseName is { Length: > 0 }
            && (Packs.TryGetValue(baseName, out multiplier) || Clothes.TryGetValue(baseName, out multiplier)))
            return true;
        multiplier = 1f;
        return false;
    }

    /// <summary>
    /// Un valor ausente, no finito o no positivo cuenta como 1, igual que un <c>stealth mult</c> negativo.
    /// </summary>
    public static float Sanitize(float multiplier) =>
        float.IsFinite(multiplier) && multiplier > 0f ? multiplier : 1f;

    public static float Combine(params float[] multipliers)
    {
        double total = 1.0;
        foreach (float multiplier in multipliers)
            total *= Sanitize(multiplier);
        return Sanitize((float)total);
    }

    public static float Of(GameRecord? record) =>
        record is null ? 1f : Sanitize(record.GetFloat(Field, 1f));

    public static float OfRecord(string? recordId) =>
        recordId is { Length: > 0 } && ByRecord.TryGetValue(recordId, out float multiplier) ? multiplier : 1f;

    public static bool IsContainer(string? recordId) =>
        recordId is { Length: > 0 } && Containers.Contains(recordId);

    public static bool IsWornSection(string? section) =>
        section is "backpack_attach" or "head" or "shirt" or "armour" or "legs" or "boots";

    public static float Worn(CharacterCold? cold, GameDatabase? data)
    {
        if (cold?.Inventory is not { } inventory) return 1f;
        double total = 1.0;
        foreach (var item in inventory.Items)
        {
            if (!IsWornSection(item.Section)) continue;
            total *= data?.Find(item.Record) is { } record ? Of(record) : OfRecord(item.Record);
        }

        return Sanitize((float)total);
    }

    public static float CachedWorn(CharacterId id) =>
        ByCharacter.TryGetValue(id, out float multiplier) ? multiplier : 1f;

    public static float Applied(float multiplier, bool enabled) =>
        enabled ? Sanitize(multiplier) : 1f;

    public static float Effective(float stored, float multiplier) =>
        (float)(Math.Max(0.0, stored) * Sanitize(multiplier));

    public static string Format(float multiplier) =>
        Sanitize(multiplier).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "x";

    /// <summary>
    /// Escribe <c>trading mult</c> en las mochilas y prendas de la lista. Si un registro no está cargado, se salta.
    /// </summary>
    public static void Write(ModDataContext context)
    {
        WriteType(context, FcsRecordType.Container);
        WriteType(context, FcsRecordType.Armour);
    }

    static void WriteType(ModDataContext context, FcsRecordType type)
    {
        foreach (var record in context.Data.OfType(type))
        {
            if (!TryListed(record.BaseName, out float multiplier)) continue;
            context.Edit(record.StringId).Floats[Field] = multiplier;
            context.Log($"{record.BaseName} ({record.StringId}): {Field} {Format(multiplier)}");
        }
    }

    public static void Remember(GameDatabase data)
    {
        ByRecord.Clear();
        Containers.Clear();
        RememberType(data, FcsRecordType.Container, container: true);
        RememberType(data, FcsRecordType.Armour, container: false);
    }

    static void RememberType(GameDatabase data, FcsRecordType type, bool container)
    {
        foreach (var record in data.OfType(type))
        {
            if (container) Containers.Add(record.StringId);
            float multiplier = Of(record);
            if (Math.Abs(multiplier - 1f) > 0.0001f)
                ByRecord[record.StringId] = multiplier;
        }
    }

    public static void RememberWorn(World world)
    {
        ByCharacter.Clear();
        var data = TownIdentity.PopulationOf(world)?.Db;
        for (int slot = 0; slot < world.Characters.HighWater; slot++)
        {
            if (world.Characters.Cold(slot) is not { IsPlayer: true } cold) continue;
            float multiplier = Worn(cold, data);
            if (Math.Abs(multiplier - 1f) > 0.0001f)
                ByCharacter[cold.Id] = multiplier;
        }
    }
}
