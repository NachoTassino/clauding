# Materiales y reacciones

## Clasificación (solo referencia; el juego no la usa)

**Reales (42):** Rock, Regolith, Metal, Ice, Ore, Tank (tanque de hidracina), Sand, Water, Oil, Acid, Lava (escoria fundida), Blood, Fire, Smoke, Steam, Oxygen, Hydrogen, Methane, CO2, Plasma, Thermite, Cryo (nitrógeno líquido), Hydrazine, DryIce, MethaneIce, RadOre (mineral de uranio), O2Tank, CryoTank, Snow, Basalt, Obsidian, Rust, Scrap, Moss, Amber, Sulfur, Ash, Glass, Drum, Crate, Rubble, Bedrock (roca muy dura).

**Ficción (6):** Hull (blindaje de casco), Sludge, Lift (lift gel), Crystal, Fungus, Spores.

`Air` es vacío: no cuenta como material.

## Criterio

Química real como base para los materiales reales. Si la realidad no muestra nada, manda la jugabilidad (como en Noita): tiene que verse una interacción creíble. Primero los líquidos contra todo; los gases después.

## Implementado el 2026-12-22

La propuesta de abajo está en el juego (tabla en `Reactions.cs`, densidades en `World.cs`), con estas diferencias:

- **Afuera a propósito:** barro (W7), óxido por agua (W12), N₂ que se evapora (N4).
- **W9:** el agua no derrite el hielo y a la nieve le forma una costra de hielo. Derretir encadenaba y podía licuar un cometa entero.
- **W10, W11:** el agua que hierve hielo seco o de metano puede congelarse, para que no lo consuma todo.
- **H2:** el óxido queda como metal limpio, así una capa de óxido no vacía una pileta de hidracina.
- **O1:** el fuego sigue pasando al petróleo como antes (1 en 3); con 1 en 8 la llama moría a mitad del charco.
- **Termita:** lo que funde queda más frío que ella y se apaga a pocas celdas. Antes un grano se comía casi toda una roca de prueba (2951 de 2964 celdas).

## Líquidos: realidad contra juego actual

Fuente: conocimiento general, **sin verificar en la web**. Las filas de ácido, hidracina y termita las escribí sin el subagente (su búsqueda se cortó).

Densidad hoy (mayor se hunde): Lava 6, Blood 4.1, Water 4, Cryo 3.5, Sludge 3, Acid 2.9, Hydrazine 2.5, Oil 1.

| # | Par | En la realidad | En el juego, antes de implementar |
|---|---|---|---|
| D1 | Densidades | De liviano a pesado: N₂ líquido ≈ petróleo, agua ≈ hidracina, sangre, ácido concentrado, lava | Ácido e hidracina flotan sobre el agua; el N₂ queda muy por encima del petróleo |
| W1 | Agua + lava | Hierve; costra negra arriba | Obsidiana + vapor |
| W2 | Agua + ácido | Se diluye y calienta, puede salpicar | Nada |
| W3 | Agua + petróleo | No se mezclan; el petróleo flota | Solo capas (correcto) |
| W4 | Agua + sangre | Se diluye | Nada (la sangre se hunde) |
| W5 | Agua + N₂ líquido | El N₂ hierve, el agua se congela, niebla | Hielo; el N₂ se gasta, sin niebla |
| W6 | Agua + hidracina | Se mezclan del todo | Nada |
| W7 | Agua + arena / regolito | Se infiltra: arena apelmazada, barro | Solo se hunde la arena |
| W8 | Agua + ceniza | Lodo alcalino | Nada |
| W9 | Agua + nieve / hielo | La nieve se vuelve aguanieve; el hielo flota y se funde | Nada |
| W10 | Agua + hielo seco | Burbujea, CO₂, niebla | Nada |
| W11 | Agua + hielo de metano | Burbujea metano | Nada |
| W12 | Agua + metal / chatarra | Se oxida (con oxígeno), lento | Nada |
| W13 | Agua + musgo / cajón | Se empapan; el cajón flota | Nada |
| W14 | Agua + fuego / plasma | Apaga el fuego; el plasma la evapora | Vapor (correcto) |
| W15 | Agua + roca, vidrio, azufre, gases | Nada observable | Nada |
| O1 | Petróleo + fuego / plasma / lava | Se enciende y arde en superficie, humo negro | Solo con oxígeno al lado; en vacío no prende |
| O2 | Petróleo ardiendo + agua | El agua no lo apaga: salpica y esparce | El agua apaga todo fuego |
| O3 | Petróleo + arena / regolito / madera / musgo | Los empapa; arden como mecha | Nada |
| O4 | Petróleo + N₂ líquido | Se espesa y solidifica | Nada |
| O5 | Petróleo + roca, vidrio, metal, ámbar | Solo mojado | Nada |
| A1 | Ácido + petróleo | No se mezclan; capas | Nada |
| A2 | Ácido + sangre / musgo / madera | Carboniza y destruye materia orgánica | Come musgo y cajón; con sangre nada |
| A3 | Ácido + lava | Hierve, vapores acres | Nada |
| A4 | Ácido + N₂ líquido | Se congela | Nada |
| A5 | Ácido + metal / chatarra | Corroe y libera hidrógeno | Metal a óxido; come chatarra; sin hidrógeno |
| A6 | Ácido + óxido | Lo disuelve | Lo come |
| A7 | Ácido + roca / escombro / basalto | Silicato casi inerte; con carbonatos burbujea CO₂ | Se lo come todo y humea |
| A8 | Ácido + arena / vidrio / obsidiana | Inerte | La arena se la come; vidrio y obsidiana inertes |
| A9 | Ácido + hielo / nieve | Funde y se diluye | Los consume como si fueran roca |
| A10 | Ácido + ceniza | Neutraliza, burbujea | La come |
| A11 | Ácido + mena sulfurada / mena de uranio | Gas tóxico / disuelve el uranio lento | Las come |
| A12 | Ácido + hidracina | Reacción violenta con calor | La enciende |
| A13 | Ácido + tanques de O₂ / N₂ | Corroe hasta que ceden | Revientan |
| L1 | Lava + petróleo / musgo / madera / ámbar | Arden | Solo con oxígeno; madera y ámbar nunca |
| L2 | Lava + nieve / hielo | Funde y hierve, costra | Funde; no se enfría la lava |
| L3 | Lava + hielo seco | Sublima de golpe, enfría la lava | CO₂; no se enfría |
| L4 | Lava + hielo de metano | Se disocia y el metano arde | Suelta metano (arde con oxígeno) |
| L5 | Lava + arena / vidrio | La arena vitrifica poco; el vidrio funde | Arena a vidrio; vidrio nada |
| L6 | Lava + roca / basalto / regolito | Refunde apenas el borde | Nada (salvo quemado de termita) |
| L7 | Lava + metal / chatarra | Se pone al rojo; el acero no funde, el aluminio sí | Nada |
| L8 | Lava + azufre | Funde y arde, llama azul | Solo con oxígeno |
| L9 | Lava + tanques | Sube la presión y revientan | Nada |
| L10 | Lava + CO₂ / frío | Forma costra y se apaga | Solo la escoria de termita se enfría |
| B1 | Sangre + lava / fuego / plasma | Hierve y carboniza: vapor, ceniza | Lava: obsidiana + vapor |
| B2 | Sangre + N₂ líquido | Se congela | Hielo común |
| B3 | Sangre + arena / ceniza / regolito | Se absorbe, barro rojo | Nada |
| B4 | Sangre + metal | Corrosiva, oxida lento | Nada |
| N1 | N₂ líquido + lava | Hierve sobre colchón de gas; la lava hace costra | Roca + vapor |
| N2 | N₂ líquido + fuego / plasma | Apaga; niebla | Correcto |
| N3 | N₂ líquido + vapor / CO₂ / metano | Condensa a nieve / hielo seco / hielo de metano | El vapor vuelve a agua; resto nada |
| N4 | N₂ líquido + cualquier sólido templado | Hierve y se evapora | No se evapora solo |
| N5 | N₂ líquido + metal / musgo | Los vuelve quebradizos | Nada |
| H1 | Hidracina + fuego / lava / plasma | Arde | Arde y detona (correcto) |
| H2 | Hidracina + óxido | El óxido la descompone: gas y calor | Nada |
| H3 | Hidracina + N₂ líquido | Se congela | Nada |
| T1 | Termita (polvo) + lava / plasma / fuego | Prende con calor muy alto; la llama suelta apenas | El fuego la prende fácil |
| T2 | Termita ardiendo + agua | No se apaga; salpica vapor | La escoria con agua hace obsidiana |

## Mis ajustes sobre la propuesta de abajo

- **Dejar afuera W7 (barro):** pide un material nuevo y ablanda las paredes del nivel.
- **Dejar afuera W12 (agua oxida el metal):** el óxido es frágil, así que plataformas junto al agua podrían caerse solas.
- **Dejar afuera N4 (el N₂ se evapora al vacío):** vaciaría las piletas de los niveles y de la sala de debug.
- **Por verificar:** la escoria caliente de termita podría propagarse sin fin por la roca (lectura de código, sin probar).

---

## Noita: reacciones de líquidos, ID por ID

**Versión:** números de noita.wiki.gg (hay cambios de rate de abril de 2024). El funcionamiento interno del fuego y de las reacciones sale del README de `noita-rust`, ingeniería inversa del ejecutable hecha por un tercero (una sola fuente, no oficial). No pude abrir `materials.xml`. No encontré los valores propios del aceite (`fire_hp`, `autoignition_temperature`, `temperature_of_fire`); solo los valores por defecto del motor.

## Respuesta corta
- **En Noita no hace falta un material oxígeno.** "Aire" es la celda vacía.
- La causa de lo que vio el usuario está en `World.Ignite`: el aceite exige `Oxidized()`, y tu vacío nunca cuenta.
- **Arreglo:** que el vacío (o una llama) encima del aceite alcance para que arda. El oxígeno pasa a ser acelerador, no requisito.

## Fuego y oxígeno en Noita
1. **Encender no mira el aire.** El objetivo debe ser `burnable`, no estar ardiendo y pasar una tirada según `autoignition_temperature`.
2. **Seguir ardiendo sí mira el aire** (`requires_oxygen`, por defecto 1).
   - Cada tick la celda intenta poner una llama en una celda **vacía** de las 3 de arriba.
   - Si no lo logra, pierde 1 de intensidad (10 por defecto). Al llegar a 0 se apaga.
3. **¿Arde el aceite sin aire al lado?** Prende y puede contagiar unos ticks, pero se ahoga; arde sostenido solo en la superficie. La wiki coincide: un cuerpo en llamas sumergido en aceite se apaga y no lo enciende.
4. **Agua contra fuego:** `[fire]+water → [fire]+steam` (20). Se gasta el agua, no la llama. La wiki dice que el agua casi no sirve contra materiales ardiendo, salvo en mucha cantidad.
5. **Lava contra combustible:** `[lava]+[burnable] → [lava]+fire` (8), sin mirar el aire.

**Fuentes en desacuerdo:** la guía de mods de la wiki dice que `requires_oxygen=1` quema todo y `0` solo los bordes. La ingeniería inversa indica lo contrario. Le creo a la segunda porque describe el código.

## Mecanismos generales
- **Probabilidad:** cada celda elige **1 vecino al azar de 4** y tira contra el rate. Tu motor mira los 4 y corre a 30 pasos/s. Suponiendo Noita a 60 ticks/s, **odds ≈ 200 / rate** (inferencia mía): 80→3, 50→4, 20→10, 8→25, 5→40, 3→67, 1→200.
- **Densidad:** la más pesada baja y el 75 % de los intentos falla. Tu `TryMove` ya hace lo mismo.
- **Sin temperatura:** derretir y congelar son filas con tags (`[meltable_to_water]`, `[freezable]`, `[cold]`). No falta un campo de temperatura.
- **Lo que te falta:**
  - (a) aire = vacío para el fuego;
  - (b) llama que sobreviva junto al combustible;
  - (c) filas contra `Air` (evaporación). La tabla ya las admite, solo hay que escribirlas.
- **No hace falta:** ReqReaction, blobs, dirección ni celda "ardiendo".

## Cambios base, primero esto
1. **`Ignite`, caso default:** `if (Oxidized(x,y,z) || m == Mat.Oil && Vented(x,y,z)) Set(Fire)`. `Vented` = alguna de las 3 celdas de arriba es Air, Fire u Oxygen.
2. **`Sim.Burn`:** `fed` también verdadero si el vecino es `Oil`. Hoy en vacío la llama pierde 7 de vida extra por paso y muere enseguida.
3. **`Rule(Fire, Oil, 8, act: Ignite)`** (hoy 3), para que el charco dure.
4. **`Rule(Lava, Oil, 25, outB: Fire)`**, antes de la fila `Tag.Fuel`. Es necesaria: el aceite flota, la lava lo toca por abajo y ahí `Vented` da falso.
5. **`Rule(Steam, Tag.Cold, 30, outA: Water)`** (hoy 1). Si no, toda niebla fría vuelve a agua al instante.
6. **`Harness.cs:366` exige que el aceite NO arda en vacío (18 celdas intactas).** Esa prueba debe cambiar.

## Tabla
"Sin fila" = no aparece en las páginas de wiki que leí. Los números son rates. `Rule` usa tu firma actual. La primera fila de un par gana: las específicas van antes que las de tags.

| ID | Qué hace Noita | Cómo aplicarlo |
|---|---|---|
| D1 | Aceite 1, ácido 2.9, frío 3, agua 4, sangre 4.1, lava 6. El ácido flota: no es realista | Para realismo: Oil 1, Cryo 1.1, Water 4, Hydrazine 4.05, Blood 4.1, Acid 4.6, Lava 6 |
| W1 | Roca + vapor (80) | Dejar igual (odds 1 a 3) |
| W2 | El ácido disuelve el agua: gas inflamable (50) | `Rule(Acid, Water, 30, outA: Water, spent: 2, outB: Steam)`: diluye y hierve |
| W3 | Sin fila; capas | Nada |
| W4 | Sin fila; capas (4 contra 4.1) | `Rule(Water, Blood, 60, outB: Water)` |
| W5 | Agua a hielo (90), el frío no se gasta; la niebla sale del contacto con aire (20) | `Rule(Cryo, Water, 2, outA: Steam, spent: 3, outB: Ice)` |
| W6 | No existe hidracina | `Rule(Water, Hydrazine, 40, outB: Water)`: la diluye |
| W7 | Tierra + agua: aire + barro (5). Arena: sin fila | Arena nada. Regolito necesita material Mud: `Rule(Water, Regolith, 40, outA: Air, outB: Mud)`. Ojo: ablanda paredes del nivel |
| W8 | Ceniza: no la encontré | `Rule(Water, Ash, 40, outB: Sludge)`, o Mud si lo creás |
| W9 | El hielo enfría el agua (8) y se derrite al aire (1); el agua fría recongela junto al hielo (35) | `Rule(Water, Snow, 60, outB: Water)`; `Rule(Water, Ice, 600, outB: Water)`. Snow a densidad 3.5 para que flote |
| W10 | No existe | `Rule(Water, DryIce, 10, outB: CO2)` |
| W11 | No existe | `Rule(Water, MethaneIce, 30, outB: Methane)` |
| W12 | Acero + `[water]`: óxido (1), sin pedir oxígeno | `Rule(Water, Metal, 600, outB: Rust)`. Chatarra no: Rust es sólido y la pegaría |
| W13 | Musgo y madera: sin fila | Nada |
| W14 | El agua se vuelve vapor y la llama sigue (20) | `Rule(Fire, Water, 2, outA: Smoke, spent: 3, outB: Steam)`. Plasma igual que hoy |
| W15 | Sin fila con agua; el vapor condensa sobre sólidos (3) | Nada |
| O1 | Lava lo prende (8); arde en superficie | Cambios base 1 a 4 |
| O2 | El agua no lo apaga bien; el aceite flota y sigue | Sale solo con W14 + cambio 2. Sin salpicadura especial en Noita |
| O3 | Sin fila; el aceite solo mancha | Nada. Mecha = material nuevo, no lo haría ahora |
| O4 | Sin fila | `Rule(Cryo, Oil, 20, outA: Steam)`: el frío hierve, el aceite queda |
| O5 | Solo mancha | Nada, o tinte visual |
| A1 | Sin fila; capas | Nada |
| A2 | Come sangre, musgo y madera: gas inflamable (50) | Falta sangre: `Rule(Acid, Blood, 14, outA: Smoke, spent: 4, outB: Ash)` |
| A3 | Sin fila | `Rule(Lava, Acid, 2, outA: Obsidian, spent: 4, outB: Smoke)` |
| A4 | El ácido disuelve al líquido frío (50) | `Rule(Cryo, Acid, 4, outA: Steam, spent: 3, outB: Ice)` |
| A5 | Come acero y suelta **gas inflamable** (50) | `Rule(Acid, Metal, 14, outA: Hydrogen, spent: 6, outB: Rust)`; `Rule(Acid, Scrap, 14, outA: Hydrogen, spent: 3, outB: Air, stop: true)` |
| A6 | Lo come (50) | Dejar igual |
| A7 | Come la roca (50) | Dejar igual: jugabilidad, como Noita |
| A8 | **Come arena** (50); vidrio inmune | Ya igual a Noita. Para realismo, sacar Sand de Corrodible |
| A9 | Los come (50) | `Rule(Acid, Ice, 14, outA: Water, spent: 4, outB: Water)`; igual con Snow |
| A10 | Ceniza: no la encontré | `Rule(Acid, Ash, 6, outA: Water, spent: 3, outB: CO2)` |
| A11 | No existen esas menas | Dejar igual (ya humea) |
| A12 | No existe | Dejar igual |
| A13 | Sin fila de tanques | Dejar igual |
| L1 | `[burnable]` a fuego (8), sin mirar aire | `Rule(Lava, X, 25, outB: Fire)` para Moss y Fungus; `flam: true` a Crate y Amber y la misma fila. Tank, Hydrazine, Thermite y gases siguen con Ignite |
| L2 | Hielo a agua (60), y esa agua enfría la lava (80) | Ya ocurre en cadena según tu tabla: el agua creada toca la lava. Verificar en juego |
| L3 | No existe; parecido: frío congelado a líquido (80) | `Rule(Lava, DryIce, 1, outA: Basalt, spent: 4, outB: CO2)` |
| L4 | No existe | Dejar igual |
| L5 | **La arena se vuelve lava** (80); vidrio a vidrio fundido (80) | Mantener arena a vidrio. Vidrio nada: si pasara a Lava, toda la arena acabaría en lava |
| L6 | Roca y tierra: humo + fuego, muy lento (3) | Nada: un lago permanente se comería el nivel |
| L7 | Acero fijo a metal fundido (30); piezas (80) | `Rule(Lava, Scrap, 40, outB: Lava)`. Metal no, por el diseño de niveles |
| L8 | El azufre arde, pero sin fila con lava | `Rule(Lava, Sulfur, 25, outB: Fire)` |
| L9 | Sin fila de tanques | `Rule(Lava, O2Tank, 40, act: Rupture, stop: true)`; igual con CryoTank |
| L10 | Solo la enfrían los líquidos; CO2 no existe | CO2 nada; el frío ya está (N1) |
| B1 | Lava: roca volcánica + vapor (70). Fuego: sin fila | Lava igual. `Rule(Fire, Blood, 6, outA: Smoke, spent: 2, outB: Ash)` |
| B2 | Existe sangre congelada, pero la sangre no es `[freezable]` | Dejar igual |
| B3 | Sin fila | Nada, o tinte |
| B4 | No oxida: la sangre no tiene `[water]` | Nada |
| N1 | Roca densa + vapor helado (70) | Dejar igual |
| N2 | El frío pasa a vapor helado (80), o ambos a vapor (20) | Dejar igual |
| N3 | Sin fila con vapor | `Rule(Cryo, Steam, 2, outB: Snow)`; `Rule(Cryo, CO2, 6, outA: Air, spent: 3, outB: DryIce)`; igual Methane a MethaneIce |
| N4 | Se evapora **al tocar aire** (20), no sólidos | `Rule(Cryo, Air, 60, outA: Steam)` |
| N5 | Existe acero congelado; no encontré cómo se forma | Nada |
| H1 | No existe | Dejar igual |
| H2 | No existe | `Rule(Rust, Hydrazine, 10, outB: Hydrogen)` |
| H3 | No existe | `Rule(Cryo, Hydrazine, 4, outA: Steam, spent: 3, outB: Ice)` |
| T1 | No existe; pólvora + lava: fuego (8) | `Rule(Fire, Thermite, 60, act: Ignite)`; lava y plasma igual que hoy |
| T2 | Parecido: polvo ardiendo + agua sigue ardiendo y el agua se vuelve **fuego** (20) | Una Rule no alcanza: la termita ardiendo es Lava con `heat>0`. En `Sim.Slag`, si `molten` y el vecino es Water: Water a Steam sin apagar la escoria |

## Intención de diseño
Petri Purho lo resume así (vía 80.lv): el fuego mira en una dirección al azar e intenta encender ese píxel; si es agua, sale vapor. No encontré una explicación del desarrollador sobre el oxígeno.

## Ideas para el juego
- Vacío: el aceite arde lento y por arriba. Con oxígeno: rápido y violento. Conserva la identidad espacial sin dejar materiales muertos.
- Ácido sobre metal que suelta hidrógeno crea cadenas (corroer, acumular, explotar), como el gas inflamable de Noita.

## Confianza
- **Verificado en la wiki:** rates, densidades, tags, aceite que necesita aire, agua poco eficaz.
- **Probable (una fuente):** pasos internos del fuego, 1 vecino de 4, 75 % de rechazo.
- **Sin verificar:** conversión 200/rate, valores de fuego del aceite, ceniza, y todo "sin fila" (ausencia en wiki, no en el XML).
- **Las odds de filas sin rate de Noita son propuestas mías.** No ejecuté nada en el motor.

## Fuentes
- https://github.com/alfiearmadillo/noita-rust (README)
- https://80.lv/articles/noita-a-game-based-on-falling-sand-simulation/
- https://noita.wiki.gg/wiki/Documentation:_Reaction
- https://noita.wiki.gg/wiki/Modding:_Making_a_custom_material
- https://noita.wiki.gg/wiki/Material_Information_Table
- noita.wiki.gg/wiki/ + Oil, Fire, Water, Lava, Acid, Blood, Freezing_Liquid, Freezing_Vapour, Ice, Snow, Steam, Steel, Rusted_Metal, Rock_(Material), Sand, Soil, Glass, Wood, Moss, Sulphur, Flammable_Gas, Gunpowder
- Categorías de la wiki: Materials_tagged_with_corrodible, _burnable, _freezable

**No revisado y riesgos:**
- No vi la charla de GDC ni el XML original.
- Leyendo `Sim.Slag`: la escoria caliente crea más escoria con calor nuevo (roca 1/120 por paso, 140 a 250 pasos de vida), así que podría propagarse sin fin. Por eso evité `MeltToSlag` en L5 a L7. Conviene probarlo.
- Las filas lentas (W9 hielo, W12) mantienen agua despierta: medir rendimiento.
