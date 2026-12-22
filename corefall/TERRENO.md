# Terreno: Noita contra lo nuestro (2026-12-22)

Fuentes: los archivos del Noita instalado en esta máquina (`data.wak`, solo lectura, para estudiar; no se copió ningún asset), su documentación de modding, la entrevista a Nolla en 80.lv y la wiki. **[V]** verificado, **[I]** inferencia.

**Hecho el 2026-12-22:** etapas 1 (apoyo por material, roca floja colgante en el nivel 1), 4 (hp, dureza y potencia de armas con los números de Noita) y 6 (textura, bordes y pared propios). Pendientes: 2, 3 y 5. La tabla «Lado a lado» describe el juego de antes.

## Las tres capturas

En Noita no hay una regla "si no tiene apoyo, cae". **Decide el material.** Dos rocas casi iguales pueden comportarse distinto.

| Captura | Qué pasa | Certeza |
|---|---|---|
| 1. Columna con linterna | La columna es de un material fijo. La linterna es un cuerpo aparte, colgado con una articulación "a la superficie cercana" que se rompe si ese cuerpo cambia | Linterna [V], material de la columna [I] |
| 2. Se parte y cae | Material "fijo hasta romperse": al dañarlo se recalcula la forma y el pedazo suelto pasa a ser un cuerpo con física | Mecanismo [V], que sea este [I] |
| 3. Cortado, no cae | Terreno estático común (`rock_static`): no tiene gravedad. Una isla cortada queda flotando, y es normal en Noita | [V] |

## Cómo funciona Noita

**Clases de materia** (conteo en `materials.xml`) [V]: 103 estáticos (nunca caen), 87 polvos, 100 líquidos, 26 gases, 18 fuegos y 132 sólidos con física.

**Los sólidos con física tienen un tipo de apoyo** (`solid_static_type`) [V]: 0 nace suelto; 1 siempre fijo; 2 fijo hasta romperse; 3 rotura de árbol (madera); 5 rotura de hielo. Algunos estáticos se convierten en cuerpo al dañarse (hielo, tubos, cierta roca) [V].

**Cuerpos con física** [V salvo aclaración]: son píxeles movidos por Box2D. Si se les borra un píxel se recalcula la forma y pueden partirse. Chocan entre sí, flotan, empujan arena y líquidos, y el jugador puede pararse encima. En cada cuadro se quitan de la grilla, se mueven y se vuelven a dibujar en ella [I].

**El terreno estático solo se mueve si:** una explosión grande lo recorta en pedazos, un script afloja el techo, o su material se convierte en cuerpo [V]. Quedar desconectado no alcanza.

**Daño** [V]: rayos desde la explosión con una energía; cada píxel cuesta su `hp` y cada arma tiene una dureza máxima que puede romper. Tierra fija 19.000, roca 100.000, roca dura 200.000: el mismo disparo abre tierra y apenas marca piedra.

**La mina** (primer nivel) [V]: forma con piezas Wang dibujadas a mano; relleno por ruido con roca húmeda (fija), tierra compactada (fija), **tierra y carbón en polvo** y vetas de cobre y oro; salas hechas a mano con madera y piedra que sí se rompen. Buena parte de la sensación de derrumbe viene de los polvos mezclados [I].

**Las celdas duermen** hasta que algo las toca (cuadros de 64×64 con rectángulo sucio) [V].

**El aspecto** [V]: textura propia por material, sellos de borde (distintos en roca, madera y ladrillo), color de contorno y una pared de fondo dibujada.

## Lado a lado

| Tema | Noita | Nosotros hoy | Distancia |
|---|---|---|---|
| Qué cae | Propiedad propia del material | Cae solo lo "frágil" (hielo, vidrio, óxido...): la misma cifra decide cuánto aguanta un golpe y si cae | Chica |
| Roca común | Flota si se corta | Igual: la sostiene la pared | Ninguna |
| Pedazo cayendo | Sólido: se le dispara, se pisa, choca con otros | Los tiros lo atraviesan, no se pisa, no choca con otros pedazos; solo lastima | **Grande** |
| Al frenar | Sigue siendo cuerpo, inclinado | Se endereza a 90° y vuelve a ser celdas; máximo 24 a la vez | Media |
| Explosión grande | Recorta pedazos de terreno y los suelta | Solo rompe celdas | Media |
| Daño | hp de 800 a 200.000 más dureza máxima | Mismo método de rayos, con hp 1 o 0,5 | Media |
| Tierra suelta | Polvo mezclado en el terreno | Regolito y roca son sólidos fijos | Media |
| Al cargar el nivel | Todo duerme | Se despierta todo: arena y nieve se derrumban solas | Chica |
| Colgantes | Articulaciones | `Mounts.cs`: se caen si pierden su celda | Chica |
| Aspecto | Textura y bordes dibujados | Ruido calculado y borde iluminado | Media |

Hoy se puede ver la captura 2 con **hielo, vidrio u óxido**, y la 3 con roca o regolito.

## Cómo aplicarlo, por etapas

| # | Etapa | Qué se ve | Desventajas |
|---|---|---|---|
| 1 | **Apoyo como propiedad aparte** (fijo / fijo hasta romperse / suelto) y conversión al dañar. Una roca "floja" para el nivel 1 | Tus capturas 1 a 3 | Dos rocas parecidas se comportan distinto (le pasa a Noita). Conviene distinguirlas por color o borde |
| 2 | **Pedazos sólidos**: se escriben en la grilla mientras caen; choques entre pedazos; sin enderezar | Pisarlos, dispararles, partirlos en el aire | La más difícil: huecos al rotar, jugador atrapado, pilas inestables, más carga (sobre todo en web) |
| 3 | **Polvos en el terreno y celdas dormidas** | Derrumbes al excavar, nada se mueve al entrar | Líquidos y polvos pueden verse "colgados" hasta que se los toca |
| 4 | **Tabla de hp y dureza** por material y arma | Cada material se siente distinto | Con las armas iniciales la roca casi no se rompe: cambia cómo se juega |
| 5 | **Explosiones que recortan pedazos** | Derrumbes grandes | Puede tapar pasillos; más cuerpos a la vez |
| 6 | **Aspecto**: textura y sellos de borde propios | Terreno más "fiel" | Hay que dibujar el arte; no se usa el de Noita |

Recomiendo 1 → 2 → 3, probando en el nivel 1 entre cada una.

## Lo que no se puede igualar tal cual, y por qué

- **Qué fragmento queda fijo** al partirse un material rompible: Noita es código cerrado y no está documentado. Propongo: queda el que sigue tocando terreno.
- **La sensación exacta de Box2D.** Unity trae Box2D, pero usarlo obliga a generar colisiones del terreno en vivo y a resolver la vuelta del cilindro; conviene ampliar nuestra física.
- **El mundo por partes de 512 sin fin**: el nuestro es un nivel fijo que se envuelve. No afecta a estas capturas.
- **Rendimiento en el navegador**: sin hilos, las etapas 2 y 5 pueden pesar. Hay que medir.
- **Arte y niveles de Noita**: son suyos; hacemos los nuestros.
