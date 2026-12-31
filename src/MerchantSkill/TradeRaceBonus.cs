using Meitou.Data.Gameplay.Bodies;

namespace MerchantSkill;

/// <summary>
/// Bonus racial de experiencia de Comercio, al estilo de <c>stats good</c> / <c>stats bad</c>.
/// Solo cubre las subrazas jugables. No cambia el precio de venta: solo la velocidad a la que sube la habilidad.
/// </summary>
internal static class TradeRaceBonus
{
    static readonly Dictionary<string, float> ById = new(StringComparer.OrdinalIgnoreCase)
    {
        ["5346-stick_people.mod"] = 0.15f,   // Hive Prince
        ["18019-gamedata.base"] = 0.10f,     // Scorchlander
        ["17-gamedata.quack"] = 0.05f,       // Greenlander
        ["17946-stick_people.mod"] = 0f,     // Skeleton
        ["18960-gamedata.base"] = -0.05f,    // Hive Worker Drone
        ["18961-gamedata.base"] = -0.10f,    // Hive Soldier Drone
        ["5276-chareditor.mod"] = -0.15f,    // Shek
    };

    static readonly Dictionary<string, float> ByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Hive Prince"] = 0.15f,
        ["Príncipe de la Colmena"] = 0.15f,
        ["Príncipe del Enjambre"] = 0.15f,
        ["Scorchlander"] = 0.10f,
        ["Chamusklandés"] = 0.10f,
        ["Greenlander"] = 0.05f,
        ["Verdenés"] = 0.05f,
        ["Skeleton"] = 0f,
        ["Esqueleto"] = 0f,
        ["Hive Worker Drone"] = -0.05f,
        ["Zángano obrero"] = -0.05f,
        ["Obrero Zángano del Enjambre"] = -0.05f,
        ["Hive Soldier Drone"] = -0.10f,
        ["Zángano soldado"] = -0.10f,
        ["Soldado Zángano del Enjambre"] = -0.10f,
        ["Shek"] = -0.15f,
    };

    public static float Bonus(RaceData? race)
    {
        if (race is null) return 0f;
        if (race.StringId.Length > 0 && ById.TryGetValue(race.StringId, out float byId))
            return byId;
        if (race.Name.Length > 0 && ByName.TryGetValue(race.Name, out float byName))
            return byName;
        return 0f;
    }

    public static float Bonus(string? stringId, string? name)
    {
        if (!string.IsNullOrEmpty(stringId) && ById.TryGetValue(stringId, out float byId))
            return byId;
        if (!string.IsNullOrEmpty(name) && ByName.TryGetValue(name, out float byName))
            return byName;
        return 0f;
    }

    public static float XpMultiplier(RaceData? race) => 1f + Bonus(race);

    public static float Apply(float amount, RaceData? race)
    {
        if (amount <= 0) return amount;
        return amount * XpMultiplier(race);
    }

    public static string Format(float bonus) =>
        (bonus * 100f).ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture) + "%";

    /// <summary>
    /// Inserta Comercio en las líneas del creador, con el mismo orden vanilla: bonus positivos y luego negativos.
    /// Un 0 % no se muestra, igual que las stats vanilla sin modificador. Devuelve una lista nueva para no alterar la caché del editor.
    /// </summary>
    public static IReadOnlyList<(string Label, string Value, bool Good)> WithEditorLine(
        IReadOnlyList<(string Label, string Value, bool Good)> lines,
        float bonus,
        string label)
    {
        if (Math.Abs(bonus) < 0.0001f || string.IsNullOrWhiteSpace(label))
            return lines;

        bool good = bonus > 0f;
        var next = new List<(string Label, string Value, bool Good)>(lines.Count + 1);
        next.AddRange(lines);
        if (good)
        {
            int at = next.FindLastIndex(line => line.Good) + 1;
            next.Insert(at, (label, Format(bonus), true));
        }
        else
        {
            next.Add((label, Format(bonus), false));
        }

        return next;
    }
}
