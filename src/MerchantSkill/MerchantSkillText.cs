namespace MerchantSkill;

internal static class MerchantSkillText
{
    public const string Domain = "merchant.skill";

    public static readonly Dictionary<string, string> Spanish = new(StringComparer.Ordinal)
    {
        ["Trading"] = "Comercio",
        ["The skill of getting better selling margins by trading between towns. Its effect applies when the town of origin and destination are different. Newly traded items have a lock time of {1} hours during which they grant no more experience or extra cats. Selling from a pack animal's inventory grants no experience and no cat bonus."] =
            "La habilidad de obtener mejores márgenes de venta al comerciar entre ciudades. Su efecto se aplica cuando la ciudad de origen y destino es diferente. Los objetos recién comerciados tienen un tiempo de bloqueo de {1} horas durante el que no dan más exp ni cats extra. Vender desde el inventario de un animal de carga no da exp ni bonificación de cats.",
        ["Sell price: {1}"] = "Precio de venta: {1}",
        ["Trading trade-type goods between different towns. Travelling with Trading gear worn."] =
            "Comerciar con bienes de tipo comercio entre diferentes ciudades. Viajar con equipo de Comercio puesto.",
        ["Trading trade-type goods between different towns."] =
            "Comerciar con bienes de tipo comercio entre diferentes ciudades.",
        ["Origin"] = "Procedencia",
        ["Crafted"] = "Fabricada",
        ["Custom"] = "Custom",
        ["Value without Trading bonus"] = "Valor sin bonif. comerciante",
        ["-Trading skill effect"] = "-Efecto en habilidad de Comercio",
        ["Lower margin of experience per sale"] = "Margen inferior de exp. por venta",
        ["Lower sale price margin, in cats. Default 50."] =
            "Margen inferior de precio de venta, en cats. Por defecto 50.",
        ["Upper margin of experience per sale"] = "Margen superior de exp. por venta",
        ["Upper sale price margin, in cats. Default 4000."] =
            "Margen superior de precio de venta, en cats. Por defecto 4000.",
        ["Exp. lock hours"] = "Horas de bloqueo de Exp.",
        ["Game hours a stack sold in another town cannot grant Trading margin or experience again."] =
            "Horas de juego durante las que una pila vendida en otra ciudad no puede volver a dar margen ni experiencia de Comercio.",
        ["Gear modifiers"] = "Modificadores de equipo",
        ["Worn backpacks and clothing multiply Trading for sell prices and grant slow Trading experience while moving. Turn off to keep Trading without those bonuses."] =
            "Las mochilas y la ropa puestas multiplican Comercio en el precio de venta y dan experiencia lenta de Comercio al moverse. Desactívalo para usar Comercio sin esos bonus.",
        ["Debug logging"] = "Registro de depuración",
    };

    public static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
    {
        ["Trading"] = "Trading",
        ["The skill of getting better selling margins by trading between towns. Its effect applies when the town of origin and destination are different. Newly traded items have a lock time of {1} hours during which they grant no more experience or extra cats. Selling from a pack animal's inventory grants no experience and no cat bonus."] =
            "The skill of getting better selling margins by trading between towns. Its effect applies when the town of origin and destination are different. Newly traded items have a lock time of {1} hours during which they grant no more experience or extra cats. Selling from a pack animal's inventory grants no experience and no cat bonus.",
        ["Sell price: {1}"] = "Sell price: {1}",
        ["Trading trade-type goods between different towns. Travelling with Trading gear worn."] =
            "Trading trade-type goods between different towns. Travelling with Trading gear worn.",
        ["Trading trade-type goods between different towns."] =
            "Trading trade-type goods between different towns.",
        ["Origin"] = "Origin",
        ["Crafted"] = "Crafted",
        ["Custom"] = "Custom",
        ["Value without Trading bonus"] = "Value without Trading bonus",
        ["-Trading skill effect"] = "-Trading skill effect",
        ["Lower margin of experience per sale"] = "Lower margin of experience per sale",
        ["Lower sale price margin, in cats. Default 50."] =
            "Lower sale price margin, in cats. Default 50.",
        ["Upper margin of experience per sale"] = "Upper margin of experience per sale",
        ["Upper sale price margin, in cats. Default 4000."] =
            "Upper sale price margin, in cats. Default 4000.",
        ["Exp. lock hours"] = "Exp. lock hours",
        ["Game hours a stack sold in another town cannot grant Trading margin or experience again."] =
            "Game hours a stack sold in another town cannot grant Trading margin or experience again.",
        ["Gear modifiers"] = "Gear modifiers",
        ["Worn backpacks and clothing multiply Trading for sell prices and grant slow Trading experience while moving. Turn off to keep Trading without those bonuses."] =
            "Worn backpacks and clothing multiply Trading for sell prices and grant slow Trading experience while moving. Turn off to keep Trading without those bonuses.",
        ["Debug logging"] = "Debug logging",
    };
}
