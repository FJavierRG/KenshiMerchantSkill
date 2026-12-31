# Merchant Skill

Mod de código para **Meitou 0.57.0 o posterior** (Kenshi). Añade la habilidad **Comercio**.

Vender en otra ciudad mercancía comprada o fabricada en otro sitio paga más y da experiencia. El mismo objeto no se puede vender, recomprar y volver a cobrar una y otra vez.

Funciona en partidas ya empezadas, en un jugador y en cooperativo. Compatible con **Supply Lines** (`PZASupplyLines`).

## Instalación

1. Copia la carpeta `MerchantSkill` a `Kenshi\mods\`.
2. Activa **MerchantSkill** en el lanzador de Meitou. Si usas Supply Lines, actívalo también.
3. Arranca el juego. En la ventana de habilidades, **Comercio** sale en la columna de ciencias, a nivel 0.

La carpeta lista para copiar está en `dist\MerchantSkill\`.

## Idioma

El mod usa el idioma de la partida. En inglés muestra **Trading**; en español, **Comercio**. El resto de textos de la ficha, los tooltips y los ajustes siguen el mismo idioma. Si el juego está en otro idioma, se ven los textos en inglés.

## Qué hace

- Cada personaje del jugador tiene Comercio de 0 a 100. Sube con la misma curva que el resto de habilidades. El bonus usa el nivel con decimales.
- Algunas mochilas y prendas civiles llevan `trading mult`, el mismo tipo de campo que `stealth mult` o `dexterity mult`. Mientras están puestas, multiplican el Comercio efectivo para el precio de venta. Varias piezas se multiplican entre sí. El tooltip muestra el multiplicador como el resto de efectos de equipo (`1.20x`). El tick **Modificadores de equipo** los activa o desactiva.
- Moverse con esas piezas puestas da experiencia de Comercio muy despacio: 0,5 de experiencia por hora de juego y por cada `1,00x` de equipo por encima de `1,00x`. Un conjunto de `×1,75` da alrededor de 0,375 de experiencia por hora. Un sombrero `×1,05` da 0,025. Parado, inconsciente o cargado no cuenta. Las ventas siguen usando el nivel guardado. Con **Modificadores de equipo** apagado, el viaje no da experiencia.

| Mochila | Comercio |
| --- | --- |
| Wooden Backpack | ×1,10 |
| Trader's Wooden Backpack | ×1,15 |
| Traders Backpack Medium | ×1,15 |
| Traders Backpack Large | ×1,20 |
| Shopkeeper goods bag | ×1,20 |
| Shopkeepers Backpack | ×1,20 |

| Pieza | Hueco | Comercio |
| --- | --- | --- |
| Trader's Leathers | Torso | ×1,20 |
| Noble's Robe | Torso | ×1,15 |
| Noble's Trousers | Piernas | ×1,05 |
| Cargopants | Piernas | ×1,05 |
| Cargopants (colored) | Piernas | ×1,05 |
| Monk Pants | Piernas | ×1,05 |
| Cap | Cabeza | ×1,05 |
| Square Goggles | Cabeza | ×1,05 |
| Wool Hat | Cabeza | ×1,05 |
| Straw Hat | Cabeza | ×1,05 |
| Sandogasa | Cabeza | ×1,05 |
| Cloth Shirt | Camisa | ×1,05 |
| Black Cloth Shirt | Camisa | ×1,05 |
| Turtleneck | Camisa | ×1,05 |
| Dyed Turtleneck | Camisa | ×1,05 |
| White Vest | Camisa | ×1,05 |
| Leather Hive Vest | Camisa | ×1,05 |
| Drifter's Boots | Calzado | ×1,05 |

Con 50 de Comercio y Traders Backpack Large, el nivel efectivo es 60. Con 100, 120. Una pieza en el inventario, sin poner, no cuenta. Cargopants `[padded]`, `[reinforced]` y `[sneaky chain]` no entran: son otras piezas.
- La raza modifica la experiencia de Comercio, igual que en las stats vanilla. No cambia el precio de venta.

| Subraza | Experiencia |
| --- | --- |
| Príncipe de la Colmena | +15 % |
| Scorchlander | +10 % |
| Greenlander | +5 % |
| Esqueleto | 0 % |
| Zángano obrero | −5 % |
| Zángano soldado | −10 % |
| Shek | −15 % |

El resto de razas queda en 0 %. En el creador de personajes, la tabla de estadísticas por raza muestra Comercio cuando el bonus no es 0 %, igual que las stats vanilla. En el tablón de ESTADO, Comercio muestra el mismo porcentaje racial y el mismo párrafo de bonus de experiencia que las demás skills.
- Comprar no da experiencia ni descuento. El objeto queda marcado con la ciudad del mercader.
- Vender en la misma ciudad de origen es una venta normal: sin bonus, sin experiencia. Se borra la marca y el mercader puede apilarlo con el resto.
- Al vender en **otra ciudad**, si se sabe de dónde viene y no es esa misma ciudad, el precio de venta sube un **0,5 % por nivel** (en nivel 100, +50 %) y esas unidades dan experiencia.
- La experiencia sale de los cats cobrados, sin contar el bonus: 1000 cats dan 1 punto. Cada unidad de la venta se aplica por separado, así que vender un bloque enseña lo mismo que vender esas unidades de una en una. Además mira el precio de cada unidad. En nivel 0, una unidad de 50 cats o más da la experiencia completa. En nivel 100, hace falta que valga 4000. Entre medias, ese mínimo va subiendo. Si la unidad vale menos, la experiencia baja en proporción, hasta un 5 %. Un saco de cobre sigue siendo mercancía barata aunque vendas muchos. Un CPU o un núcleo de IA siguen dando experiencia completa en niveles altos.
- Esa venta en otra ciudad deja la marca de origen, no se apila con mercancía de otro origen y bloquea las unidades **48 horas de juego**. Mientras dura el bloqueo no hay bonus ni experiencia en ninguna ciudad. Lo ya vendido no se apila con lo del mismo origen que aún no se ha vendido. Da igual a qué hora caduque el bloqueo o a qué precio se vendió: eso no separa la pila.
- Si recompras durante el bloqueo, el objeto sigue siendo de la ciudad de origen. Cuando el bloqueo caduca, una compra normal lo marca con la ciudad actual.
- Lo fabricado en una ciudad queda marcado con esa ciudad. Lo fabricado en tu asentamiento o fuera de una ciudad queda como `Custom`: cualquier ciudad cuenta como otra ciudad.
- Si no se sabe el origen, o el mercader no está en ninguna ciudad, la venta es la del juego base.
- Recomprar al momento, con la ventana aún abierta, devuelve los mismos cats y no da experiencia. Si devuelves al mismo mercader lo que acabas de comprar, cuenta como venta: en la ciudad de origen se borra la marca y el stock se apila.
- Lo que compran los NPCs en un mostrador no recibe marca, bonus ni bloqueo. Solo se marcan los tratos de personajes de una facción humana.

## Configuración

Ajustes → Mods → Merchant Skill.

| Opción | Por defecto | La usa el servidor |
| --- | --- | --- |
| Margen inferior de exp. por venta | 50 | Sí |
| Margen superior de exp. por venta | 4000 | Sí |
| Horas de bloqueo de Exp. | 48 | Sí |
| Modificadores de equipo | Sí | Sí |
| Depuración | No | No |

Los dos márgenes son precios en cats: 50 y 4000 por defecto. El inferior es el precio a partir del cual una venta enseña del todo en nivel 0. El superior, en nivel 100. Entre medias, ese precio va subiendo con el nivel.

El bonus de venta es 0,5 % por nivel. Las ventas dan experiencia. Lo fabricado por el jugador cobra el bonus de otra ciudad. El bloqueo se agrupa por horas enteras para que las pilas se fusionen. La procedencia sale en el tooltip. Esos valores quedan fijos en el código.

Los valores por defecto también están en `MerchantSkill.default.json`. El juego guarda los cambios en `meitou.user.json`.

## Tooltips

Con un comercio abierto, debajo de `Valor de venta`:

- `Valor sin bonif. comerciante: c.46`

Es lo que pagarían por una unidad en esa ciudad, sin el bonus de Comercio. En una recompra no sale, porque ahí el precio es el del recibo.

Si se conoce el origen:

- `Procedencia: Squin`
- `Procedencia: Custom`

Si no se conoce, no se inventa una ciudad. Los objetos de partidas anteriores al mod se venden con normalidad y no reciben el bonus de otra ciudad.

## Pruebas en el juego

1. Compra cobre en Squin y véndelo en Squin: precio normal, sin experiencia, se apila con el stock.
2. Compra cobre en Squin y véndelo en Heng: precio con bonus, experiencia, pila aparte y bloqueo.
3. Recompra ese cobre en Heng durante el bloqueo: sigue siendo de Squin. Si lo vuelves a vender en Heng, no hay bonus ni experiencia.
4. Llévalo a otra ciudad durante el bloqueo: tampoco hay bonus ni experiencia.
5. Espera 48 horas y cómpralo en Heng: pasa a ser de Heng.
6. Recompra inmediata: mismos cats del recibo, sin experiencia.
7. Fabrica mercancía de comercio en tu asentamiento y véndela en una ciudad: hay bonus.
8. Carga una partida anterior al mod: los objetos no tienen marca ni una ciudad inventada.
9. Divide una pila: las dos partes conservan origen y bloqueo.
10. Mete mercancía en un contenedor o pásala a otro personaje: la marca no se borra.
11. En el creador de personajes, un Príncipe de la Colmena muestra `Comercio +15%` y un Shek `Comercio -15%`. Un Esqueleto no muestra la línea.
12. En ESTADO, un Príncipe de la Colmena muestra `+15%` en Comercio y el párrafo racial de experiencia. Un Shek muestra `-15%`. Un Esqueleto no muestra bonus.
13. El tooltip de Traders Backpack Large muestra `-Trading skill effect` `1.20x`. El de Trader's Leathers muestra `1.20x`. Con 50 de Comercio y esa mochila puesta, una venta en otra ciudad usa nivel efectivo 60. Sin la mochila, usa 50. La experiencia de la venta sigue el nivel guardado.
14. Con el conjunto de comerciante puesto, camina un rato: Comercio sube muy despacio. Parado, no sube. Con **Modificadores de equipo** apagado, el viaje no da experiencia.

## Multijugador

El anfitrión calcula precios, experiencia, marcas y bloqueos. Los clientes no cambian eso por su cuenta.

Conviene comprobar:

- Dos jugadores con niveles distintos de Comercio.
- Pasar mercancía de un jugador a otro: se conservan origen y bloqueo.
- Guardar, cargar, reiniciar el servidor y volver a entrar.

Para el chequeo de Meitou, con una carpeta de guardado:

```text
meitou-tools mod-check <carpeta_del_guardado> --mod <ruta>\dist\MerchantSkill
```

## Compilar y tests

Hace falta el SDK .NET 11 y Meitou 0.57.0 en `%LOCALAPPDATA%\Meitou\versions\0.57.0`.

```text
dotnet build src\MerchantSkill\MerchantSkill.csproj -c Release
dotnet test tests\MerchantSkill.Tests\MerchantSkill.Tests.csproj -c Release
```

Los tests cubren marcas, precios, transferencias, experiencia, bonus racial, multiplicador de equipo, experiencia de viaje y la curva de niveles. El inventario completo hay que probarlo en el juego.

## Limitaciones conocidas

- Un mercader que no está en ninguna ciudad no da el bonus: no hay ciudad de destino.
- Si en la misma pila hay unidades de recompra y unidades nuevas, el juego saca primero las de recompra. Si las mueve todas juntas, las nuevas pueden quedar marcadas como las recompradas.
- El bloqueo caducado se quita cada hora de juego, no en el mismo instante. Mientras tanto, un objeto guardado en un cofre puede seguir sin apilarse con mercancía nueva del mismo origen.
- El tooltip puede ir un momento por detrás de la hora del mundo.
- Si un NPC compra un objeto que un jugador ya había vendido, el objeto conserva su ciudad de origen.
- El manifiesto pide Meitou 0.57.0 o posterior. El mod se compiló contra 0.57.0. Si una versión nueva cambia el motor por dentro, puede dejar de cargar.
- La línea de Comercio en la tabla de raza del creador se añade con Harmony sobre `EditorRaceStats.RaceStatLines`, un método interno de Meitou. No hay API oficial para esa tabla. Si una versión futura cambia ese método, Comercio puede dejar de salir ahí. El bonus de experiencia no depende de ese parche.
- El bonus racial de Comercio en ESTADO se pinta con Harmony sobre métodos internos del tablón (`StatsWindow` y `MeitouStatsWindow`). No hay API oficial para el multiplicador racial de las skills de mods. Si una versión futura cambia esos métodos, el porcentaje puede dejar de verse. El bonus de experiencia no depende de esos parches.

## Estructura

- `src\MerchantSkill\` código del mod
- `tests\MerchantSkill.Tests\` tests
- `dist\MerchantSkill\` mod instalable
