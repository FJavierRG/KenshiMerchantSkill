using Meitou.Modding;

namespace MerchantSkill;

/// <summary>
/// Ajustes del mod. Los márgenes, el bloqueo y el equipo los manda el servidor, para que coincidan en cooperativo.
/// El resto de reglas de Comercio queda fijo en las constantes.
/// </summary>
public sealed class MerchantSkillSettings
{
    public const float BonusPerLevel = 0.005f;
    public const float ExperienceMultiplier = 1f;
    public const float LockBucketHours = 1f;
    public const bool CraftedBonus = true;

    [Setting("Lower margin of experience per sale", Min = 1, Max = 50000, Step = 1, Server = true,
        Hint = "Lower sale price margin, in cats. Default 50.")]
    public float LowerSaleXpMargin { get; set; } = 50f;

    [Setting("Upper margin of experience per sale", Min = 1, Max = 50000, Step = 50, Server = true,
        Hint = "Upper sale price margin, in cats. Default 4000.")]
    public float UpperSaleXpMargin { get; set; } = 4000f;

    [Setting("Exp. lock hours", Min = 1, Max = 168, Step = 1, Server = true,
        Hint = "Game hours a stack sold in another town cannot grant Trading margin or experience again.")]
    public float LockHours { get; set; } = 48f;

    [Setting("Gear modifiers", Server = true,
        Hint = "Worn backpacks and clothing multiply Trading for sell prices and grant slow Trading experience while moving. Turn off to keep Trading without those bonuses.")]
    public bool GearModifiers { get; set; } = true;

    [Setting("Debug logging")]
    public bool Debug { get; set; }
}
