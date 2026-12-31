using System.Globalization;
using System.Numerics;
using Meitou.Game.Ui;
using Meitou.Modding;

namespace MerchantSkill;

internal sealed class MerchantSkillUi(MerchantSkillSettings settings, ModContext context) : IUiExtension
{
    public string Id => "merchant.skill.ui";

    public void Register(UiRegistration registration)
    {
        registration.AddItemTooltipLines(TooltipLines);
    }

    static readonly Vector4 TipMain = new(0xaf / 255f, 0xa6 / 255f, 0x8b / 255f, 1f);
    static readonly Vector4 TipGood = new(0xa8 / 255f, 0xb7 / 255f, 0x74 / 255f, 1f);
    static readonly Vector4 TipBad = new(0x59 / 255f, 0x23 / 255f, 0x1a / 255f, 1f);

    IEnumerable<UiItemTooltipLine> TooltipLines(UiItemTooltipContext item)
    {
        float gear = TradeGear.OfRecord(item.Record);
        if (settings.GearModifiers && Math.Abs(gear - 1f) > 0.0001f)
        {
            yield return new UiItemTooltipLine(
                context.Tr("-Trading skill effect"),
                TradeGear.Format(gear))
            {
                After = TradeGear.IsContainer(item.Record) ? "Dodge skill effect" : "Dexterity effect",
                Style = new UiLineStyle(TipMain, gear > 1f ? TipGood : TipBad),
            };
        }

        if (MerchantSkillRuntime.TryUnitSellBase(item.Record, TradeTags.StackingTags(item.Tags), item.Level, item.Quality, item.Tick, out long basePrice))
        {
            yield return new UiItemTooltipLine(
                context.Tr("Value without Trading bonus"),
                "c." + basePrice.ToString(CultureInfo.InvariantCulture))
            {
                After = "Sell value",
            };
        }

        if (!MerchantSkillRuntime.IsTradeRecord(item.Record)
            || !TradeTags.TryParse(item.TagOf(TradeTags.ModId), out var tag))
            yield break;

        tag = TradeTags.StripExpired(tag, MerchantSkillRuntime.GameHours);
        if (tag.Origin == OriginKind.Purchased && tag.TownId.Length > 0)
            yield return new UiItemTooltipLine(context.Tr("Origin"), TownIdentity.CachedDisplayName(tag.TownId));
        else if (tag.Origin == OriginKind.Crafted && tag.TownId.Length > 0 && !TownIdentity.IsCustom(tag.TownId))
            yield return new UiItemTooltipLine(context.Tr("Origin"), TownIdentity.CachedDisplayName(tag.TownId));
        else if (tag.Origin == OriginKind.Crafted)
            yield return new UiItemTooltipLine(context.Tr("Origin"), context.Tr("Custom"));
    }
}
