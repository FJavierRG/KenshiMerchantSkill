using System.Globalization;
using Meitou.Simulation.Items;

namespace MerchantSkill;

internal enum OriginKind : byte
{
    Unknown = 0,
    Purchased = 1,
    Crafted = 2,
}

internal readonly record struct TradeTag(int Version, OriginKind Origin, string TownId, int LockUntilHour, long SoldUnitPrice = 0)
{
    public const int CurrentVersion = 1;

    public bool HasLock => LockUntilHour > 0;

    public bool LockActive(double gameHours) => HasLock && gameHours < LockUntilHour;

    public bool HasSoldPrice => SoldUnitPrice > 0;

    public TradeTag WithoutLock() => this with { LockUntilHour = 0, SoldUnitPrice = 0 };

    public TradeTag WithLock(int untilHour) => this with { LockUntilHour = untilHour };

    public TradeTag WithSoldUnitPrice(long unitPrice) => this with { SoldUnitPrice = Math.Max(0, unitPrice) };
}

/// <summary>
/// Marca que el mod guarda en cada objeto: origen, bloqueo y precio de la última venta.
/// </summary>
internal static class TradeTags
{
    public const string ModId = "merchant.skill";

    public static bool TryParse(string? raw, out TradeTag tag)
    {
        tag = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var parts = raw.Split('|');
        if (parts.Length < 3) return false;
        if (!parts[0].StartsWith('v') || !int.TryParse(parts[0].AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int version))
            return false;

        OriginKind origin = parts[1] switch
        {
            "p" => OriginKind.Purchased,
            "c" => OriginKind.Crafted,
            "u" => OriginKind.Unknown,
            _ => OriginKind.Unknown,
        };
        if (parts[1] is not ("p" or "c" or "u")) return false;

        string town = parts[2];
        int lockHour = 0;
        long soldUnit = 0;
        for (int i = 3; i < parts.Length; i++)
        {
            string part = parts[i];
            if ((part.StartsWith('h') || part.StartsWith('x'))
                && int.TryParse(part.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                lockHour = Math.Max(lockHour, Math.Max(0, parsed));
            else if (part.StartsWith('c')
                && long.TryParse(part.AsSpan(1), NumberStyles.Integer, CultureInfo.InvariantCulture, out long coins))
                soldUnit = Math.Max(0, coins);
        }

        tag = new TradeTag(version, origin, town, lockHour, soldUnit);
        return true;
    }

    public static string Format(TradeTag tag)
    {
        string origin = FormatOrigin(tag);
        if (tag.LockUntilHour <= 0) return origin;
        string locked = origin.Length == 0
            ? $"v{tag.Version}|u||h{tag.LockUntilHour.ToString(CultureInfo.InvariantCulture)}"
            : origin + "|h" + tag.LockUntilHour.ToString(CultureInfo.InvariantCulture);
        if (tag.SoldUnitPrice > 0)
            locked += "|c" + tag.SoldUnitPrice.ToString(CultureInfo.InvariantCulture);
        return locked;
    }

    /// <summary>
    /// Solo el origen.
    /// </summary>
    public static string FormatOrigin(TradeTag tag)
    {
        char origin = tag.Origin switch
        {
            OriginKind.Purchased => 'p',
            OriginKind.Crafted => 'c',
            _ => 'u',
        };
        string town = tag.Origin is OriginKind.Purchased or OriginKind.Crafted ? tag.TownId : "";
        if (tag.Origin == OriginKind.Unknown || town.Length == 0 && tag.Origin != OriginKind.Crafted)
            return "";
        if (tag.Origin == OriginKind.Crafted && town.Length == 0)
            town = TownIdentity.CustomId;
        return $"v{tag.Version}|{origin}|{town}";
    }

    /// <summary>
    /// Lo que se compara para apilar: origen y si ya se vendió. La hora y el precio no cuentan.
    /// </summary>
    public static string FormatStacking(TradeTag tag)
    {
        string origin = FormatOrigin(tag);
        if (!tag.HasLock) return origin;
        return origin.Length == 0
            ? $"v{tag.Version}|u||t"
            : origin + "|t";
    }

    public static string StackingTags(string? tags)
    {
        tags ??= "";
        string merchant = Meitou.Content.ItemTags.Of(tags, ModId);
        if (merchant.Length == 0) return tags;
        if (!TryParse(merchant, out var tag)) return tags;
        return Meitou.Content.ItemTags.With(tags, ModId, FormatStacking(tag));
    }

    public static bool SameStackingTags(ItemInstance a, ItemInstance b) =>
        StackingTags(a.Tags) == StackingTags(b.Tags);

    /// <summary>
    /// Al unir dos pilas iguales, se queda el bloqueo más largo y el precio de recompra más alto.
    /// </summary>
    public static void UnifyMerged(ItemInstance into, ItemInstance from)
    {
        if (!TryParse(into.TagOf(ModId), out var dest) && !TryParse(from.TagOf(ModId), out dest))
            return;
        TryParse(into.TagOf(ModId), out dest);
        TryParse(from.TagOf(ModId), out var src);

        if (dest.HasLock != src.HasLock) return;
        if (dest.Origin != OriginKind.Unknown && src.Origin != OriginKind.Unknown
            && (dest.Origin != src.Origin || !string.Equals(dest.TownId, src.TownId, StringComparison.Ordinal)))
            return;

        var origin = dest.Origin != OriginKind.Unknown ? dest : src;
        int until = Math.Max(dest.LockUntilHour, src.LockUntilHour);
        long price = Math.Max(dest.SoldUnitPrice, src.SoldUnitPrice);
        var next = origin;
        if (until > 0)
        {
            next = next.WithLock(until);
            if (price > 0) next = next.WithSoldUnitPrice(price);
        }
        Write(into, next);
    }

    public static TradeTag Read(ItemInstance item)
    {
        if (TryParse(item.TagOf(ModId), out var tag))
            return StripExpired(tag, currentHours: null);
        return new TradeTag(TradeTag.CurrentVersion, OriginKind.Unknown, "", 0);
    }

    public static TradeTag Read(ItemInstance item, double gameHours)
    {
        if (TryParse(item.TagOf(ModId), out var tag))
            return StripExpired(tag, gameHours);
        return new TradeTag(TradeTag.CurrentVersion, OriginKind.Unknown, "", 0);
    }

    public static void Write(ItemInstance item, TradeTag tag)
    {
        item.SetTag(ModId, Format(tag));
    }

    public static int BucketExpiry(double gameHours, float lockHours, float bucketHours)
    {
        double bucket = Math.Max(1.0, bucketHours);
        double expiry = gameHours + Math.Max(0.0, lockHours);
        return (int)Math.Ceiling(expiry / bucket) * (int)bucket;
    }

    public static TradeTag StripExpired(TradeTag tag, double? currentHours)
    {
        if (currentHours is { } hours && tag.HasLock && hours >= tag.LockUntilHour)
            return tag.WithoutLock();
        return tag;
    }

    /// <summary>
    /// Quita el bloqueo caducado. El origen se queda.
    /// </summary>
    public static bool ClearExpiredLock(ItemInstance item, double gameHours)
    {
        if (!TryParse(item.TagOf(ModId), out var tag) || !tag.HasLock || gameHours < tag.LockUntilHour)
            return false;

        Write(item, tag.WithoutLock());
        return true;
    }
}
