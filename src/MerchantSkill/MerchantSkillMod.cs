using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace MerchantSkill;

public sealed class MerchantSkillMod : IMod, IModDataPhase
{
    public const string SkillId = "merchant.trading";

    public void EditData(ModDataContext context) => TradeGear.Write(context);

    public void EditLateData(ModDataContext context) => TradeGear.Write(context);

    public void Initialize(ModContext context)
    {
        TradeGear.Remember(context.Data);
        var settings = new MerchantSkillSettings();
        context.AddSettings(settings);
        context.AddTranslations(MerchantSkillText.Domain);
        context.AddTranslations("es", MerchantSkillText.Spanish);
        context.AddTranslations("es_ES", MerchantSkillText.Spanish);
        context.AddTranslations("en", MerchantSkillText.English);
        context.AddTranslations("en_GB", MerchantSkillText.English);

        var help = new MerchantSkillHelp();
        var skill = context.AddSkill(new ModSkill(SkillId, context.Tr("Trading"), SkillColumn.Sciences)
        {
            Start = 0,
            Affects = help.Affects,
            Training = help.Training,
        });
        help.Bind(skill);
        help.Refresh(context, settings, skill.Start);

        context.AddFrame(frame =>
        {
            float level = skill.Start;
            var id = frame.Selected.Count > 0 ? frame.Selected[0] : frame.Shown;
            if (id is { } who)
            {
                int index = SkillIndex(skill);
                foreach (var character in frame.Snapshot.Characters)
                {
                    if (character.Id != who || index < 0 || index >= character.ModSkills.Count) continue;
                    level = character.ModSkills[index];
                    level = TradeGear.Effective(level, TradeGear.Applied(WornMultiplier(character), settings.GearModifiers));
                    break;
                }
            }

            help.Refresh(context, settings, level);
        });

        context.AddSystem("merchant", _ => new MerchantSkillSystem(settings, skill, context.Log), SystemAnchor.AfterPart(StandardParts.Trade));
        context.AddUi(new MerchantSkillUi(settings, context));
        TradeTagPatches.Apply(context.Harmony);
        RaceStatPatches.SkillLabel = () => context.Tr("Trading");
        RaceStatPatches.TryApply(context.Harmony, context.Log);
        StatsRacePatches.TryApply(context.Harmony, context.Log);
        context.Log("Merchant Skill ready.");
    }

    static int SkillIndex(ModSkill skill)
    {
        var skills = ModSkills.All;
        for (int i = 0; i < skills.Count; i++)
            if (ReferenceEquals(skills[i], skill)) return i;
        return -1;
    }

    static float WornMultiplier(CharacterSnapshot character)
    {
        if (character.ItemGrid is { } grid)
        {
            float worn = 1f;
            foreach (var item in grid.Items)
            {
                if (!TradeGear.IsWornSection(item.Section)) continue;
                worn = TradeGear.Combine(worn, TradeGear.OfRecord(item.Record));
            }

            return worn;
        }

        return TradeGear.CachedWorn(character.Id);
    }
}
