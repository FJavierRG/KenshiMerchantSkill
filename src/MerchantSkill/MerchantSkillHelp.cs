using System.Collections;
using System.Globalization;
using System.Reflection;
using Meitou.Modding;
using Meitou.Simulation.Bodies;

namespace MerchantSkill;

/// <summary>
/// Textos de la ficha de Comercio. Se actualizan al abrirla, con el nivel del personaje y los ajustes actuales.
/// </summary>
internal sealed class MerchantSkillHelp
{
    static readonly PropertyInfo DescriptionProperty = typeof(ModSkill).GetProperty(nameof(ModSkill.Description))!;

    readonly LiveLines _affects = new();
    readonly LiveLines _training = new();
    ModSkill? _skill;
    string _description = "";

    public IReadOnlyList<string> Affects => _affects;

    public IReadOnlyList<string> Training => _training;

    public void Bind(ModSkill skill) => _skill = skill;

    public void Refresh(ModContext context, MerchantSkillSettings settings, float level)
    {
        int hours = Math.Max(1, (int)Math.Round(settings.LockHours));
        string multiplier = (1.0 + TradePricing.Bonus(level, MerchantSkillSettings.BonusPerLevel)).ToString("0.00", CultureInfo.CurrentCulture) + "x";
        string description = context.Tr(
            "The skill of getting better selling margins by trading between towns. Its effect applies when the town of origin and destination are different. Newly traded items have a lock time of {1} hours during which they grant no more experience or extra cats. Selling from a pack animal's inventory grants no experience and no cat bonus.",
            hours);

        _affects.Set(context.Tr("Sell price: {1}", multiplier));
        if (settings.GearModifiers)
        {
            _training.Set(context.Tr(
                "Trading trade-type goods between different towns. Travelling with Trading gear worn."));
        }
        else
        {
            _training.Set(context.Tr("Trading trade-type goods between different towns."));
        }

        if (_skill is null || description == _description) return;
        _description = description;
        DescriptionProperty.SetValue(_skill, description);
    }
}

internal sealed class LiveLines : IReadOnlyList<string>
{
    string[] _lines = [];

    public void Set(params string[] lines) => _lines = lines;

    public int Count => _lines.Length;

    public string this[int index] => _lines[index];

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_lines).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
