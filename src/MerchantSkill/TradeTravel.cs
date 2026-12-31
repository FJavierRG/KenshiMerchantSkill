using Meitou.Simulation.Session;

namespace MerchantSkill;

/// <summary>
/// Experiencia lenta de Comercio al moverse con equipo de <c>trading mult</c>.
/// El ritmo es experiencia por hora de juego y por cada 1,00x de multiplicador por encima de 1,00x.
/// </summary>
internal static class TradeTravel
{
    /// <summary>
    /// El mismo umbral con el que el juego considera que un personaje se está moviendo.
    /// </summary>
    public const float MinSpeed = 0.1f;

    /// <summary>
    /// Conjunto de referencia del valor por defecto: Traders Backpack Large, Trader's Leathers y cuatro piezas ×1,05.
    /// </summary>
    public const float ReferenceOutfit = 1.75f;

    public const float DefaultXpPerHour = 0.5f;

    public static double HoursOfTick(float tickSeconds) =>
        tickSeconds > 0f ? tickSeconds / GameClock.SecondsPerGameHour : 0;

    public static bool IsMoving(float velocityX, float velocityZ) =>
        velocityX * velocityX + velocityZ * velocityZ > MinSpeed * MinSpeed;

    /// <summary>
    /// Parte del multiplicador puesto que pasa de 1. Sin bonus de equipo, 0.
    /// </summary>
    public static float GearShare(float wornMultiplier) =>
        Math.Max(0f, TradeGear.Sanitize(wornMultiplier) - 1f);

    public static float Amount(double hours, float wornMultiplier, float xpPerHour, float experienceMultiplier)
    {
        if (hours <= 0 || xpPerHour <= 0 || experienceMultiplier <= 0) return 0;
        float share = GearShare(wornMultiplier);
        if (share <= 0) return 0;
        return (float)(hours * xpPerHour * share * experienceMultiplier);
    }
}
