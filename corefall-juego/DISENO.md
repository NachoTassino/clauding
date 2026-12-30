# Núcleo nuevo: diseño

**Objetivo:** que agua, arena, fuego, cajas y el jugador se sientan como en Noita. Se aprueba haciendo lo mismo en los dos, lado a lado. No entra nada más hasta que se sienta bien.

El juego completo quedó congelado en la etiqueta `corefall-freeze-2026-12-22`.

## Medidas (tomadas de tu Noita)

- Sala de **4700 × 484 celdas**, vista por una ventana de 854 × 484 que sigue al jugador: once veces el ancho y el doble de alto que la imagen de Noita (427 × 242). Se amplía en números enteros; con Z se ve entera.
- **60 pasos por segundo.**
- Jugador: caja de 10 × 34 celdas (lo que mide su modelo), corre a 180 celdas/s, salta a 150 (más o menos su altura), gravedad 350 celdas/s². Sube escalones de hasta 12 (de a 4 celdas por paso) y pendientes de hasta 45 grados; contra algo más empinado choca, y si queda apoyado ahí resbala (quieto sobre un objeto redondo, ya desde unos 34). Pesa 1200 sobre lo que pisa, o sea 12 en las masas de los golpes: una caja de madera de 20 × 20 pesa 10, y una de 32 × 32, 25,6.

## Materiales: los ocho del principio (más el vapor) y cinco que se agregaron

| Material | Clase | Peso por celda | Particular |
|---|---|---|---|
| Roca | fija | 10 | no se mueve |
| Arena | polvo | 6 | forma montículos |
| Agua | líquido | 4 | corre lejos de costado |
| Aceite | líquido | 1 | flota, arde |
| Lava | líquido | 6 | viscosa (avanza muy poco) |
| Madera | cuerpo rígido | 2,5 | flota en agua, se hunde en aceite, se parte, arde |
| Fuego | fuego | — | se contagia a lo que arde |
| Humo | gas | 1 | dura unos segundos |

Agregados el 2026-12-22, con sus reacciones (las de Noita salvo donde se dice):

| Material | Clase | Reacciones |
|---|---|---|
| Ácido | líquido, 2,9 | quema **agua** (esto no es de Noita, lo pidió el usuario), metal, roca, arena, madera, hielo y pólvora; lo quemado sale como gas inflamable y el ácido se gasta; con fuego o lava el ácido mismo se vuelve gas inflamable |
| Gas inflamable | gas | sube, se junta bajo los techos; una chispa lo quema todo en cadena, aunque esté disperso (salta huecos de 7 celdas; paredes no), sin empujar |
| Pólvora | polvo, 7 | fuego o lava la encienden; explota en cadena: lanza materia y cajas, rompe madera, derrite hielo; mucha junta abre cráteres en la roca, y menos en el metal; un reguero fino no la marca |
| Hielo | sólido fijo | fuego lo derrite en agua, lava lo evapora; congela la superficie del agua que toca |
| Metal | sólido fijo | la lava lo derrite (en Noita pide un fuego más fuerte); el metal derretido fragua solo en el aire y en agua se vuelve arena de metal y vapor |

Agregados después, en tres tandas de cinco (más dos que salen de las reacciones: vidrio derretido y salmuera):

| Material | Clase | Reacciones |
|---|---|---|
| Vidrio | sólido, 6 | el ácido no lo toca y no conduce; la lava y la termita lo derriten; una explosión lo borra |
| Vidrio derretido | líquido, 5 | fragua como vidrio; en agua se quiebra en arena |
| Cristal de energía | sólido, 5 | guarda la electricidad que recibe (brilla según cuánto tiene) y al llenarse la suelta toda de golpe |
| Mercurio | líquido, 13 | lo más pesado: flotan hasta piedra y metal; conduce como el metal |
| Líquido congelante | líquido, 3 | congela agua, fragua lava y metal, apaga fuego; se evapora solo, como frío |
| Cemento | líquido, 6 | corre espeso y se pone cada vez más duro y se hace piedra de afuera hacia adentro (una capa fina en unos 15 s, un bloque grueso en unos 35), también bajo el agua; lo que quedó con salida por arriba sale, lo que quedó tapado queda adentro |
| Sal | polvo, 5 | se disuelve en el agua que toca (un grano y una de agua dan dos de salmuera) y derrite hielo |
| Salmuera | líquido, 4,2 | va debajo del agua, no se congela, conduce mejor; al hervir deja sal |
| Sodio | polvo, 3,8 | quieto en seco, junto al fuego y en aceite; en agua, salmuera o ácido explota |
| Carbón | sólido, 6 | le cuesta prender y arde unas cuatro veces lo que la madera |
| Termita | polvo, 7 | derrite metal y vidrio, vuelve la arena vidrio, arde sin aire y bajo el agua; deja metal derretido |
| Oxígeno | gas | se reparte; no arde solo, pero lo que arde a su lado va varias veces más rápido |
| Gas pesado | gas | baja y llena los pozos; lo que cae en él lo abre hacia los costados; apaga lo que arde (la termita no); dura más de un minuto |
| Ácido molecular | líquido, 4,5 | espeso; quema lo mismo que el ácido, 2,5 veces más rápido (vidrio no); calentado (fuego, lava, termita) larga vapor ácido |
| Vapor ácido | gas | sale del ácido molecular caliente, **no del ácido común** (pedido del usuario: destrozaba el mapa); come techos (vidrio no) y cae como ácido |
| Electricidad | energía | suelta: chispas que saltan a lo que conduce. Adentro (`charge`): corre por metal, arena de metal y mercurio, menos por salmuera y ácido, poco por agua; enciende lo que arde; en la arena deja hilos de vidrio |
| Frío | energía | cae como nieve: congela agua, fragua lo derretido, apaga fuego, condensa vapor; se gasta. Lo que se forma solo (hielo, piedra, metal, vidrio) se suelta si no se sostiene en nada; lo dibujado queda |
| Sangre | líquido, 4,1 | hace todo lo que el agua, más espesa: hierve, se congela, apaga; mancha a quien la toca |
| Magnetismo | energía | atrae arena de metal y objetos de metal mientras dura; el terreno de metal no se mueve |

### Piedras, minerales y sus polvos

Todo sale de la tabla (`Sim/Materials.cs`): en qué se funde cada cosa y con cuánto calor (`melts`, `melting`: 1 lava, 2 termita, 3 plasma), en qué se endurece (`sets`), en qué lo vuelve el agua (`quenched`), qué gas suelta con ácido (`fizzes`) y en qué se desarma (`loosens`).

| Terreno | Qué tiene de propio |
|---|---|
| Tierra | la cava cualquier disparo; se deshace en tierra suelta |
| Arcilla | fuego y lava la cuecen y queda piedra; al ácido casi no le importa |
| Granito | muy duro: sólo láser, bombas y plasma; deja grava |
| Mármol | se quiebra; con ácido hace espuma y suelta gas pesado, que apaga el fuego |
| Obsidiana | dura de cavar y fácil de quebrar; el ácido no la toca. Sale de lava sobre nieve |
| Oro | blando y el más pesado: se hunde hasta en mercurio. El ácido no lo toca; conduce |
| Plata | conduce y guarda la carga más tiempo; **refleja los láseres** sin gastarse |
| Cobre | electrificado, hace **magnetismo** a su alrededor |
| Diamante | nada lo cava; la radiación lo hace brillar; el plasma lo vuelve carbón. Una explosión grande dentro de carbón deja **un** diamante suelto, del tamaño de todo lo que apretó |
| Uranio | larga radiación; una explosión, el plasma o demasiada radiación lo hacen estallar. Cuando ya estalló un octavo de un pedazo, o 1200 celdas, el resto unido estalla con él (`Cells.Split`) |

| Polvo | Qué tiene de propio |
|---|---|
| Tierra suelta | se compacta en tierra con cualquier peso encima (el jugador, un objeto, un líquido, otro polvo o tierra ya compacta), en medio segundo; sola, no |
| Grava | con cemento, fragua antes |
| Ceniza | neutraliza el ácido: queda agua y sal. La dejan madera y carbón al quemarse |
| Nieve | flota, se derrite en agua y con calor, y la sal la vuelve salmuera |
| Azufre | arde y su humo es vapor ácido |
| Fósforo | se prende solo al aire en unos segundos; bajo el agua se conserva |
| Polvo de oro, plata y cobre | conducen y se funden como su metal. El de oro va solo al jugador cuando lo toca, y se cuenta (`Player.Gold`) |
| Polvo de diamante | sólo el plasma lo cambia: ceniza |

Todo metal tiene su sólido, su polvo y su líquido derretido.

### Calor

Cada celda tiene su temperatura (`Sim/Warmth.cs`), en grados nuestros: la lava está a 190. El calor pasa de celda en celda, más rápido cuanto mejor lo conduce el material (`warms` en la tabla): cobre, plata y diamante, 1; acero, 0,8; plomo, 0,35; piedra, 0,1; madera, 0,02. La lava calienta también lo que tiene encima con hasta 24 celdas de aire en el medio, menos si es poca; las brasas y el metal caliente hacen lo mismo. Se pierde de a poco en el aire, y rápido en agua.

Lo que llega a su punto se derrite de a poco, por donde entra el calor: 60 estaño, zinc, plomo y soldadura; 130 los demás metales, el vidrio y la escoria; 205 el acero (la lava no alcanza; la termita y el plasma sí). Un metal muy caliente se ve al rojo, da luz, prende lo que arde, hierve el agua y derrite el hielo que toca. Una bola de bronce sobre una mesa de acero con lava abajo: primera gota a los 8 s, la mitad a los 20, toda a los 24. La temperatura no se guarda con la partida.

El hielo y la nieve se derriten a los 40. Un objeto que se derrite, se quema o se corroe no pierde materia: los pedacitos demasiado chicos para ser objeto quedan como su polvo.

### Más metales y aleaciones

**Estaño, zinc, plomo y níquel.** Los tres primeros se funden con cualquier llama (`melting` 0). El plomo frena la radiación, como todo metal. Al níquel lo atrae el imán.

Los metales derretidos que se tocan, sean cuales sean, se vuelven un solo líquido: **aleación** (`Sim/Alloys.cs`). Cada celda recuerda de qué metal era, así que los porcentajes se cuentan y no se pierde nada. Apuntándole se ve la mezcla, en qué va a terminar y cuánto falta.

- **Caliente** no se solidifica: mientras le siga entrando calor, de la lava, del fuego o de una pared más caliente que ella.
- **Quieta y sin calor**, a los 5 segundos se solidifica toda junta. Si la proporción es la de una aleación, sale esa; si no, **escoria**.
- **Margen:** 15% sobre la parte del metal que menos lleva (en el bronce, estaño de 10,6% a 14,4%), y nunca menos de un punto (acero: de 1% a 3% de carbón). De otros metales se admite hasta 1%.
- **La escoria recuerda** de qué está hecha, también como objeto, rota o en polvo. Recalentada es la misma mezcla, y se corrige agregando lo que falta: el polvo y lo derretido entran siempre; un metal sólido, sólo si la mezcla está al fuego. El agua la vuelve polvo.
- Se quiebra, conduce mal, no la atrae el imán y el ácido la come rápido. El carbón sólo entra en una mezcla con hierro.

| Aleación | De | Qué tiene de propio |
|---|---|---|
| Bronce | cobre 7, estaño 1 | más duro que los dos |
| Latón | cobre 2, zinc 1 | conduce |
| Oro rosa | oro 3, cobre 1 | el ácido no lo toca; pesado |
| Plata esterlina | plata 12, cobre 1 | refleja láseres, y es más dura que la plata |
| Electro | oro 3, plata 2 | es lo que más guarda la carga; refleja láseres |
| Cuproníquel | cobre 3, níquel 1 | el ácido no lo toca |
| Soldadura | estaño 3, plomo 2 | se funde con una llama |
| Acero | metal 49, carbón 1 | duro como la obsidiana y no se quiebra; la lava no lo funde; magnético |

El "metal" de siempre hace de hierro. En la sala, la fundición tiene un crisol por aleación (se rompe la pared de tierra y se mezclan) y un horno con escoria para corregir.

**Plasma:** la energía más caliente. Funde piedra en lava y todo lo demás que se funda; en oxígeno se propaga. Aparece cuando una chispa toca oxígeno. **Radiación:** va derecho y atraviesa todo menos el metal, perdiéndose de a poco (en líquidos, menos). Carga cristales, enciende diamantes, excita uranio, prende fósforo y gas, y lastima al jugador. A los barriles no les hace nada.

La sala mide ahora **4700 × 484**: después de la mitad vieja viene lo nuevo, con un ejemplo de cada interacción.

**La gravedad es la misma para todo** (350 celdas/s²). El peso decide qué se hunde en qué, cuánto salpica al caer y con qué velocidad se hunde en un líquido.

Agregar un material es agregar una fila.

## La grilla

- Cada celda guarda material, velocidad de caída, vida y su propio tono (el grano viaja con la celda).
- Bloques de 64 × 64 que solo se calculan si algo cambió.
- Se recorre de abajo hacia arriba, en un solo hilo. En paralelo van solo las cuentas de los objetos, los niveles de los líquidos y el dibujo.
- **Sin aire ni temperatura.** Noita no los usa, y eran la causa de que todo saliera volando.
- Polvo: cae o resbala en diagonal. Líquido: cae, resbala y corre de costado. Gas: sube. Lo más denso se hunde.

## Lo que evita que las partículas vuelen

No hay partículas aparte: **cada celda suelta lleva su velocidad en dos direcciones** dentro de la grilla. La gana por gravedad, un golpe fuerte la convierte en empuje lateral y en salpicadura, y se la pasa a lo que toca, amortiguada y con tope. La viscosidad y la cohesión son dos números más en la tabla de materiales.

Cuando un cuerpo o el jugador ocupa celdas con líquido (o un cuerpo ocupa polvo):
1. La materia pasa a las celdas que el cuerpo acaba de dejar libres, sin velocidad.
2. Si no alcanza, va a la celda libre más cercana. **Nunca se borra.**
3. Solo salpica si el golpe supera una velocidad mayor que la de correr, y la gota sale con una fracción de esa velocidad, con tope.

Caminar por el agua no genera ninguna partícula. Los valores de arranque se ajustan jugando.

## Vocabulario (acordado con el usuario)

- **Terreno:** sólidos fijos. **Materia suelta:** líquidos, polvos y gases. **Objetos** (cuerpos rígidos): dibujos de un sólido que se mueven. El jugador va aparte.
- Categorías: sólidos, líquidos, polvos, gases y **energías** (fuego, electricidad, frío y magnetismo): no pesan, duran poco y cambian la materia que tocan. Pueden ir sueltas (una llama) o dentro de un material (madera encendida).

## Cuerpos rígidos

- Pueden ser de **cualquier sólido**: madera y hielo flotan, piedra y metal se hunden. Se funden, se corroen y arden como su material.
- Un trazo es un objeto: mientras se dibuja solo se ve; al soltar el botón cobra vida.

- Motor: **Box2D v3**, en su versión en C# (Box2D.NET).
- Un cuerpo es un dibujo de píxeles. De su contorno salen los polígonos de colisión. Los arma `Sim/Outline.cs`: sigue los dos bordes con líneas rectas que no se apartan más de 0,7 celdas y junta los tramos en piezas de hasta 8 puntas; una caja queda exacta. El peso, el centro y lo que cuesta girarlo salen de los píxeles, no de las piezas. Lo prueba `OutlineTest.cs` contra todo lo que hay.
- Cada paso: se saca de la grilla, se mueve y se vuelve a escribir; lo que tapa se desplaza con las reglas de arriba.
- Al romperse, cada parte conectada pasa a ser un cuerpo, con la velocidad y el giro que le corresponden. Los pedacitos quedan como partículas.
- El terreno fijo cercano se convierte en bordes de colisión, y solo se rehace si cambió.
- Flotan según su densidad contra la del líquido que los rodea. El nivel sale de los **vasos comunicantes** (`Levels.cs`): líquido unido por debajo queda a la misma altura, también en un tubo en U de roca. Los objetos sí separan: lo que hay dentro de un bote no se une con lo de afuera. Sólo hace flotar el líquido **de afuera**: lo que un silo o un bote guarda entre sus paredes es carga. Una pared con líquido de un lado y aire del otro es un dique, y nada la levanta. Tampoco a un tapón que tiene aire abajo. Entre dos líquidos cada objeto queda donde le toca por su peso, un pistón justo se apoya en lo que encierra, y a las paredes de un recipiente en movimiento el líquido no las atraviesa.
- Al hundirse o subir, el líquido pasa directo al lugar que dejan: no queda aire adentro.
- Lo que llevan encima **les pesa** según el material (arena 6, agua 4, aceite 1 por celda): se hunden más, se inclinan si está de un lado, y pasados de peso se van a pique. Un bote flota también por el aire que tiene adentro.
- Se parten cortándolos con la goma. Las partes de menos de 6 píxeles se vuelven polvo y desaparecen.
- **La madera del terreno no cae**, igual que la roca (tecla 5 para dibujarla). Una caja o una tabla es un objeto aparte, hecho del mismo material.
- El jugador empuja una caja chica y no una grande, y se para encima: pesa sobre lo que pisa (1200), va con ello si se mueve y sube si sube. Qué pasa cuando un objeto se le viene encima está en *El jugador y los objetos*.

## Lo que se rompe con un golpe

Vidrio y hielo (`Breaking.cs`; cuánto aguanta cada uno es `snaps` en la ficha: 7 y 17 m/s para algo de peso medio). Cuenta la velocidad del choque y el peso de lo que golpea. Las grietas salen del punto del golpe y llegan más lejos cuanto más fuerte: uno justo saca una esquina, uno fuerte lo destroza. Pedazos chicos cerca y grandes lejos, siempre con bordes quebrados. Un bloque de vidrio se rompe al caer de unas 13 celdas; uno de hielo, de unas 33 o más. Cuánto aguanta todo una caída se cambia en un solo número, `Blows.Higher`.

- Los pedazos son objetos y se vuelven a romper mientras tengan 90 celdas o más. Los de menos de 24, y el ancho de las grietas, desaparecen; del hielo un tercio queda como agua, el resto se pierde.
- También se rompe lo fijo (ventanas, paredes de hielo) cuando lo golpea un objeto. Lo que golpea sigue con buena parte de su velocidad, y lo que queda sin apoyo se cae.
- El **jugador** rompe lo fino al correr, saltar o caer contra eso: vidrio de menos de 10 celdas (su ancho) y hielo de menos de 5. Cuanto más grueso, más rápido tiene que llegar. Estar parado o apoyarse no rompe nada; no se lastima.
- El tanque de ácido no se rompe a golpes: tiene su vida, como los otros barriles.

## Golpes

Lo que pega un objeto (`Sim/Blows.cs`) sale de su masa y de la velocidad del choque: nada por debajo de 4 m/s, y 60 como mucho de un solo golpe. Desde 60 celdas de alto: una caja de madera de 20 saca 7, una de 32, 12; una de 48, 18; una de 32 de piedra, 24; una bola de piedra de 33, 39. Una astilla, 0 a 3.

- **Un golpe cuenta una vez.** Durante medio segundo, otro solo saca lo que tenga de más sobre el primero, que mientras tanto se va apagando. Así un montón de cajas o una lluvia de vidrio no se suman.
- **Muñecos:** no se mueven; muestran el número.
- **Barriles:** con menos de 18 puntos no les pasa nada. Aguantan que se los empuje, apile, cargue o tire desde unas 235 celdas. Con más, pierden esa vida y se abren hacia el costado del golpe, como con un disparo.
- **Caída del jugador:** no le hace daño, desde ninguna altura (pedido, 2026-12-27). Lo que le cae encima, sí.
- **Aplastado:** 1,5 puntos por segundo bajo una caja de madera de 32, 4 bajo la bola de 33, nunca más de 5. Lo que cuesta es el golpe: la bola de 33 que le cae desde 60 celdas saca unos 38, y salir gateando de abajo, unos 2 segundos y 4 puntos más.
- Comparado con lo demás, por segundo: lava 100, ácido 35, fuego 25.

## Jugador

Control propio, **no** un cuerpo rígido (así es en Noita). Misma gravedad que todo, con su propio peso por celda (3).

- **La arena no se corre:** camina sobre ella. Solo el líquido se desplaza, y nunca se borra.
- **No camina sobre el agua:** flota hundido (unas tres cuartas partes bajo la superficie). En aceite se hunde.
- Caminar no salpica; solo un golpe más rápido que correr.
- **No es un dique:** el líquido le pasa por entre las piernas y queda igual a los dos lados, sea una capa fina o una pileta. Los polvos sí se frenan contra él.
- **Para un gas casi no está:** el gas lo atraviesa, se nivela a sus dos lados y se cierra detrás; al caminar empuja apenas un poco. Los objetos sí lo frenan.
- La corriente lo arrastra.
- Con la tecla abajo se hunde a voluntad mientras la mantenga.
- **Se agacha** (pedido, 2026-12-27): en el piso, con la tecla abajo apretada mide 20 celdas en vez de 34 y va a menos de la mitad de velocidad. Si no hay lugar para pararse, sigue agachado. En un líquido se agacha hasta la mitad de su altura; más hondo, nada.
- **Patea** (pedido, 2026-12-27; `game/Kick.cs`): con F, lo que tiene adelante hasta 15 celdas sale volando hacia arriba y adelante. La fuerza es una sola, dividida por el peso: una caja de madera va a unos 16 m/s, una de piedra a 4. También a criaturas (4 de daño) y cadáveres.
- **Sus propios disparos lo lastiman** (pedido, 2026-12-27; `Actors.Struck`): si ya salieron de él y vuelven, con todo su daño, y si estallan cerca. No los que trabajan pegados al arma (excavadores, martillo) ni los que espera a que estallen solos. Correr detrás de uno lento no lastima.
- Teclas: A y D para moverse, espacio para saltar y nadar hacia arriba, S para nadar hacia abajo, G lo lleva al mouse (para probar).

## Reacciones

Una tabla de contacto con probabilidad:
- agua + lava → roca y vapor;
- fuego + algo que arde, con aire al lado → más fuego y humo;
- el agua apaga el fuego (el agua debajo no: el aceite flotando arde);
- la lava enciende lo que arde;
- el vapor, al rato, vuelve a ser agua.

## Jetpack

Manteniendo la tecla de saltar (un toque corto solo salta). Sube a 150 celdas/s, como el salto. El tanque dura 3 segundos: en el piso se llena en medio segundo; en el aire, soltando la tecla, muy despacio. Hundido en un líquido, la misma tecla nada. Es un propulsor de **plasma** que sale de su propio tanque, así que empuja igual en el vacío; los chorros son solo dibujo y luz: no queman. En la sala empieza **infinito** (botón o tecla N).

## Vida del jugador

100 puntos, que no se recuperan solos. Los golpes de los objetos y el peso de lo que lo aplasta también sacan (ver Golpes). Por segundo, con contacto pleno: lava y lo derretido 100, ácido molecular y termita encendida 80, electricidad 40, ácido 35, fuego 25, vapor ácido 15. Las explosiones lastiman según la distancia y lo empujan. Al morir desaparece y a los dos segundos vuelve entero a donde empezó.

En la sala empieza **inmortal** (botón o tecla I): el daño se ve y las explosiones lo empujan, pero no pierde vida.

La partida termina cuando muere (`game/Run.cs`): en ese instante se borra lo guardado, con su copia, y no se vuelve a guardar; a los dos segundos y medio sale la pantalla "Moriste". Ninguna tecla lo revive. Lo que sirve para probar (dibujar, el catálogo, las teclas que cambian las reglas) anda en un nivel solo con el modo debug. En la sala de pruebas, que no es un nivel, vuelve a levantarse.

## Manchas y estados

Como en Noita: cada líquido cubre un porcentaje del cuerpo, y todos juntos no pasan de 100%. Pasado un mínimo, el efecto está entero. Lo que toca al cuerpo tapa lo que había, así que el agua limpia; moverse las sacude (unos 12 segundos caminando) y el fuego las seca. La tabla es `Stain.All` (`game/Sim/Stains.cs`) y vale igual para las criaturas.

| Mancha | De qué viene | Qué hace |
|---|---|---|
| Mojado | agua, salmuera | no se prende fuego; la electricidad daña un 50% más |
| Ensangrentado | herir de cerca, tocar sangre | no se prende fuego; 5% de que un disparo pegue x5 |
| Aceitado | aceite; herir máquinas de cerca | resbala; arde el triple de tiempo |
| Intoxicado | ácido, ácido molecular, mercurio | pierde 2% de la vida máxima cada segundo y medio, hasta quedar en 5% |
| Helado | líquido congelante | más lento; si además está mojado, se congela |
| Embarrado | cemento | más lento; no se prende fuego |
| Mareado | gas de hongos | izquierda y derecha al revés |

Estados: en llamas (3,3 s, 2% de la vida por segundo; lo apaga el agua), electrocutado (0,7 s sin moverse) y congelado (2 s sin moverse; a una criatura congelada se le hace el doble de daño). Después de quedar inmóvil hay una pausa en la que no puede volver a pasar.

## Aire

20 segundos de reserva. Baja cuando lo que le rodea la **cabeza** (tres celdas alrededor) no se puede respirar: cualquier líquido, un gas espeso (más del 40% de ese espacio; unas motas no cuentan) o polvo que le tapa la mitad de la cara. Sin aire pierde vida de a 1 punto, 10 por segundo. Al respirar se llena en 8 segundos; con **oxígeno** alrededor, en 2, incluso bajo el agua. La barra aparece cuando baja del 100%. Inmortal, el aire baja igual pero no muere.

## Polvo encima

El polvo que cae **atraviesa** al jugador: ocupa sus celdas y lo tapa (del todo; la sal deja ver un poco). El que está bajo sus pies lo sostiene como siempre. Lo que tiene adentro y encima le saca fuerza: hasta la rodilla va a la mitad y sale caminando para arriba; a la cintura, a un cuarto; bajo una montaña casi no avanza (unas 3 celdas por segundo). Con la tecla de saltar cava hacia arriba al mismo ritmo, sin gastar jetpack: de 120 celdas de arena sale en unos 20 segundos, casi sin aire. Los polvos más pesados frenan más. Los sólidos no lo atraviesan. El peso no lastima.

## Rayos

Dentro de lo que conduce, la electricidad carga un **círculo** alrededor de donde entró: 80 celdas de radio en agua, 133 en ácido (también el molecular), 200 en salmuera, 400 en mercurio y metal. Todo ese círculo daña y enciende; se ve apenas más claro. Los **rayos** (`Bolts.cs`) son solo dibujo: quebrados, con ramas, crecen en unos pasos y se apagan. En un líquido salen para todos lados, uno busca al jugador y otro algún metal; en el metal corren por la superficie. Donde la carga pasa de un material a otro nacen rayos nuevos.

**Cuánto dura** la carga en una celda: agua 0,17 s, ácido 0,3, salmuera 0,8, metal (y su arena, derretido) y mercurio 2,3. En los que dura se va debilitando, y con ella el daño, el brillo, las chispas y los rayos, que siguen naciendo mientras quede. Mientras tanto va soltando descargas a lo que toca y conduce peor; esas no vuelven a cargar a otro material, o no se apagarían nunca.

El **cristal** se ilumina según su carga: todos sus tonos suben igual, así que la textura se sigue viendo. Con más del 50% (el cristal entero, no cada celda) larga rayos violetas cortos por su superficie y hacia el aire: solo dibujo, no tocan nada.

## Lo que se ve dentro de un líquido

Una sola regla para objetos y jugador, fila por fila: está adentro si a sus costados hay una **masa** de líquido (cuatro celdas, o encerrada por algo sólido). Gotas y películas no cuentan. Un objeto que tiene aire de un lado es un dique y se ve seco. Los polvos se tiñen según cuánto líquido tienen encima. Para el jugador un objeto es una pared: al lado de un silo lleno se ve seco. Y un objeto que separa dos líquidos distintos se ve entero, como el terreno. El color no aparece de golpe: cada fila del objeto se tiñe en medio segundo, cada vez más rápido, y se seca en la mitad; así una ola que la moja un instante no deja rayas.

Los **gases** se dibujan al 70%: el 30% restante es el fondo que tienen detrás (`hides` en la tabla).

## Pruebas que salen de la tabla

Un material nuevo entra solo: todos los pares de materiales; cada objeto y el jugador dentro de cada material; todo contra cada sólido, como terreno y como objeto (tienen que perder lo mismo); y cada líquido contra una bola (dique, hundida, a medias, goteando) y sobre arena.

## La sala de pruebas

**4288 × 3392 celdas: 5 pantallas de ancho por 7 de alto** (`game/Station.cs`). El jugador empieza en el medio, con 3 pantallas arriba y 3 abajo, y nada encima suyo.

- **A su izquierda, el muestrario**: una muestra de cada material, juntas en estantes (sólidos en bloques; polvos y líquidos en vasos; gases en vidrio). Lo que no dura solo se repone.
- **A su derecha, lo que hacen entre ellos**: los experimentos (electricidad, vasos comunicantes, crisoles, horno...) en tres pisos.
- **Arriba**, aire con islas de roca. **Abajo**, cuatro capas de cuevas al azar, una por nivel de dificultad, a las que bajan dos pozos. Cada tramo de cueva es de una facción.
- La sala vieja (5400 × 484) sigue existiendo para las pruebas automáticas y para abrir partidas guardadas en ella (`Gallery`).

**El HUD** (`game/Toolbar.cs`, `App.Bar`): arriba, una pestaña por categoría (F1 a F8: sólidos, líquidos, polvos, gases, energías, objetos, criaturas, sala). Abre un panel con todo lo de esa clase; al pasar el mouse sale la ficha con sus propiedades, que se arma sola desde la tabla. Abajo, diez cosas a mano (1 a 0): apretar un número sobre algo del panel lo deja ahí. El panel se cierra al usar la sala o con ESC. Un material, objeto o criatura nuevos aparecen solos.

## Criaturas

**Segundo lote** (2026-12-28, 32 y las que salen de ellas): qué hace cada una y qué se decidió, en `CRIATURAS.md`.

51, en 5 niveles. Una fila en `game/ActorTypes.cs` (qué aguanta, cómo anda, qué hace) y un modelo en `taller/` cada una.

- **Cómo se ven** (2026-12-26): modeladas en 3D con Three.js en `taller/` y pasadas a pixel art en `art/actors/<id>.png` (`node taller/foto.mjs export <archivo> art/actors`). Hay varias variantes de cada una, ya dibujadas (`golem.png`, `golem-02.png`…: 12 de los ácaros, 3 o 4 de las demás); cada criatura toma una al azar al nacer y la conserva al guardar. Lo de transparencia 250 brilla en la oscuridad. En `actors.txt`: tamaño de cada cuadro, dónde se apoya y cuántas celdas avanza en un ciclo de pasos. Las que trepan tienen 16 inclinaciones; las que apuntan, 5 ángulos.
- **Ritmo del paso** (pedido, 2026-12-26; `Actors.Turn`): los pasos dibujados son mucho más cortos que lo que casi todas avanzan, así que no se siguen al pie de la letra: cada una da las vueltas que daría algo de su tamaño a esa velocidad, nunca más de unas 3 por segundo. El pie resbala un poco. Despacio, pisa más despacio.
- **El ciempiés va por partes** (`ciempies_links`): siete pedazos que siguen el camino por el que pasó la cabeza, así dobla las esquinas.
- **No están en la grilla**: tienen una caja que choca con lo que está parado. Sienten lo mismo que el jugador: fuego, ácido, electricidad, frío, explosiones, ahogo, objetos que les caen. Cada una resiste lo suyo.
- **Facciones**: Carroñeros, Compañía, Máquinas, Plaga, Abismo, Piedras. Todas pelean con todas, salvo Plaga y Abismo entre sí. Las Piedras no molestan a quien no las lastime.
- **Qué hacen** (`game/Actors.cs`): descansan o pasean cerca de su lugar; oyen disparos y explosiones y van a ver; ven de frente (de espaldas, solo de cerca) y si nada tapa; persiguen; al perder de vista a alguien van a donde lo vieron por última vez; algunas avisan a los suyos; los humanos heridos huyen. Eligen al enemigo más cercano, sea el jugador u otra criatura.
- **Cada una hace lo que dice su descripción** (pedido, 2026-12-26; `game/MannersTest.cs` lo comprueba):
  - Las **piedras** no hacen nada hasta que las lastiman; van solo contra quien lo hizo y a los 15 segundos lo dejan.
  - Los **acechadores** suben al techo y esperan quietos. Mientras los mirás no se mueven, pero solo por un segundo; después vienen igual, y saltan de cerca o por la espalda.
  - El **soldado** se cubre para recargar; el **recluta** huye al perder el 40 % de la vida; los **desbocados** (`sabueso`) corren más que el jugador; los **infectados** te buscan mucho más tiempo, y se levantan una vez (`rises`) si el cuerpo quedó entero y sin quemar.
  - El **saqueador** tira cartuchos desde unas 200 celdas; con menos del 35 % de la vida (`last`) corre a volarse. Los **gólems** tiran rocas y el **hinchado** escupe ácido.
  - La **larva** es ciega: va a lo que oye o lo que toca. El **vigía** ilumina a quien ve. El **dron incendiario** quema desde arriba. El **ciempiés** va por debajo de la tierra blanda y sale bajo tus pies; no cava piedra.
  - El **gólem de cristal** junta carga y la suelta de golpe; el de **hielo** deja frío; el **infectado ardiente**, fuego; el de **magma** pone al rojo lo que pisa.
  - El **espectro espejo** devuelve lo que le tiran a la cara, y su láser fija la puntería 32 pasos antes y muestra una línea (`locks`); la **entidad prismática** tira un rayo apuntado y cuatro al azar (`rays`), y devuelve triplicado todo rayo (`refracts`); el **leviatán** atrae al jugador y los objetos, y suelta esporas y polen fungi (`sheds`), del que crecen hongos (`App.Sprout`); la **catedral** no se mueve y golpea a 70 celdas.
  - **Los saltos son un golpe** (pedido, 2026-12-27): quien salta sobre alguien lo daña si pasa a menos de 9 celdas, en el aire o hasta 10 pasos después de caer (`Actors.Pounds`).
- **Medusa**: nada a empujones; cada uno la sube y la adelanta, y hasta el siguiente frena y se hunde. No dispara: se arrima por arriba y descarga unos 40 pasos sobre quien persigue, mientras siga a su alcance.
- **Las que trepan** no chocan con su caja sino con el centro del cuerpo: buscan lo que tienen cerca, se quedan siempre a la misma altura de eso y avanzan por el borde, sea piso, pared o techo. El camino solo dice si van para un lado o para el otro. El minero perfora también granito y obsidiana, pero no acero.
- **Cómo llegan** (`game/Nav.cs`): buscan camino en un mapa de cuadros de 8 × 8 celdas que se actualiza con el terreno. Las que caminan suben escalones, saltan y se dejan caer; otras van por paredes y techos, vuelan o cavan. El ciempiés abre paso en lo blando; el minero, también en la piedra.
- **Cuánto insisten** (pedido, 2026-12-27): al perderlo de vista siguen su rastro (`follows`: 15 segundos, 25 los desbocados, 40 los acechadores, un minuto los infectados), y recién después van a donde lo perdieron. Las que tienen garras (`claws`) suben por las paredes; las que tienen `jets`, por el aire; las que trepan cruzan de una pared a otra de un salto. Todo salto se prueba entero antes de darlo (`Arc`), y si no hay ninguno que llegue, siguen a pie. `game/HuntTest.cs` mide cuántas llegan a él en las cuevas: antes, de 2 a 3 de cada 9; ahora, de 6 a 9.
- **Sangran** (pedido, 2026-12-27; `bleeds`): al herirlas sale de verdad lo que llevan adentro, vivas o muertas. Las orgánicas, sangre; el ácaro corrosivo, el hinchado, el escupidor y la madre, ácido, y ninguna de esas se daña con ácido; las máquinas, aceite; los gólems, su polvo, nieve o lava.
- **Los cuerpos se cortan** (pedido, 2026-12-27; `Remains.Cut`): los disparos a un cadáver suman; al llegar a su tope, la pieza se suelta por la articulación más cercana o se parte en dos por donde pasó el tiro. Hasta 16 pedazos más que al morir. Se guardan cortados.
- **El infectado tarda un segundo en levantarse** (`Remains.Lift`): tiembla, y sus piezas vuelven a su lugar. Si mientras tanto le arrancan algo, cae de nuevo.
- **Ácaros** (pedido, 2026-12-27): no saltan hasta dos segundos después de tocar una superficie (`landed`), y los que están en un nido o al lado de uno no salen de él (`nest`): persiguen solo lo que entra.
- **Particularidades**: el que espera solo se mueve si no lo mirás; el acechador espera quieto; el del velo casi no se ve; el petardo es una bomba; la madre pare ácaros; el coro y el ojo traen derivas.
- Viven hasta 1500 celdas del jugador; más lejos quedan dormidas. No más de 160 a la vez. Se guardan con la partida.
- **Al morir** (`game/Remains.cs`) el cuerpo queda en piezas sólidas, de 4 a 14, unidas por articulaciones con tope; torretas, drones, gólems, prisma y catedral se desarman en pedazos sueltos. Cae como estaba y hacia donde lo empujó lo que lo mató. Choca con el terreno y los objetos, rueda, flota si es de carne y se hunde si es de hierro o piedra; una explosión cerca le arranca partes. **No ocupa lugar**: ni el jugador, ni las criaturas, ni el agua chocan con él; el jugador y las criaturas lo arrastran un poco al pasar y los disparos lo atraviesan y lo empujan. Quieto no cuesta nada; no se mueven más de 14 a la vez. Dura 25 segundos y se guarda con la partida. El jugador muere igual.
- Con **O** (o en Sala) dejan de atacar al jugador y siguen peleando entre ellas.

## Objetos prearmados

Una categoría aparte (`Prop.cs`), para darle vida a la sala: cada uno es una fila con nombre, material y varios dibujos celda por celda, y su botón aparece solo. El look es solo dibujo: pesa, flota, arde y se rompe como su material, y cada pedazo conserva su parte. El primero es la **caja** de madera de 20 × 20, con tres dibujos que salen al azar y espejados.

## Barriles

El **barril explosivo**, de metal y 13 × 18, con dos dibujos (rojo con llama, y acero con franja a rayas) que son iguales por dentro: 800 celdas de aceite. Tiene 100 puntos de vida (`Barrels.cs`):

- Lo daña lo mismo que al jugador, con los mismos números, y las explosiones según la distancia. Perder celdas (ácido, corte) también: un punto cada una. Un golpe fuerte o una caída de más de unas 235 celdas, también; los flojos no le hacen nada (ver Golpes).
- Con el primer daño **pierde 10 puntos por segundo solo**, y por donde lo recibió sale un chorro de aceite a presión, sin prender (hasta tres agujeros): de un costado, un arco de unas 13 celdas de alto y 50 de largo. El líquido son gotas de verdad; el chorro continuo que las une es solo dibujo. Desde el 50% larga un poco de humo; en el último 10%, chispas, que son solo dibujo (naranjas; celestes en el congelante, verdes en el ácido).
- El **agua** lo salva si le queda 30% o más y le toca al menos un cuarto del contorno: deja de perder vida y aceite, hasta que algo lo vuelva a dañar. Con menos, sigue.
- Partido en dos, la vida se queda en el pedazo más grande; el otro es chatarra.
- El jugador no lo sube como un escalón, aunque sea bajo: lo empuja o lo salta.
- En cero **explota** a las pocas décimas. Si algo que no sea la goma no deja un pedazo que valga, también.

Los otros dos viven y pierden igual; lo que cada uno tiene adentro no lo daña:

| Barril | De | Suelta | Con |
|---|---|---|---|
| Explosivo | metal | aceite | fuego |
| Congelante | metal | líquido congelante | frío: congela el agua que alcanza y apaga el fuego |
| Ácido | vidrio (al metal se lo comería) | ácido molecular | electricidad |

El botón de la barra (tecla Q) muestra sobre cada objeto con vida cuánta le queda y cuánta pierde por segundo.

Con **Shift** apretado, el pincel y la goma hacen trazos rectos: horizontales, verticales o en diagonal, según para dónde arranca. Para medir: la **regla** (tecla R) dice ancho × alto y distancia en línea recta entre dos celdas, contando las dos, y la medida queda hasta medir otra vez o cambiar de herramienta; la **grilla** (tecla X) marca una línea cada 10 celdas y una más fuerte cada 50.

## Explosiones

`Sim/Blast.cs`. Un **círculo de 105 celdas de radio**, igual para todos los barriles. Todo lo que hace termina en ese borde, y lo que aguanta en pie protege lo que tiene detrás.

- **Terreno:** cada material se rompe hasta una parte del radio según su resistencia: piedra, obsidiana, mármol y casi todo lo del terreno hasta el borde, así el agujero es tan grande como la explosión (pedido, 2026-12-27); granito 85%, hormigón 70%, metal 25%, acero 12%. **No deja escombros** (pedido, 2026-12-26): lo que rompe desaparece. Solo del oro un tercio vuela como polvo, que es del jugador. 
- **Onda expansiva:** empuja en círculo todo lo suelto, con una curva más suave que la del daño (pega fuerte más lejos). A cada columna de líquido o polvo le saca la parte de arriba, más cuanto más cerca y más liviano, y la amontona más afuera, todavía en movimiento: cerca baja el nivel y alrededor queda una cresta que sigue sola. Al agua le baja más de la mitad del nivel al lado; al mercurio, un cuarto; la arena se corre poco. Los gases se corren derecho hacia afuera. No se pierde nada.
- En un líquido más hondo que el círculo no hay cresta: se abre una burbuja de hasta 41 celdas y lo que había sale por arriba en gotas. El congelante, al agua, la congela donde está.
- **Objetos:** se rompen hasta la mitad de lo que se rompería el terreno de su material. Más lejos, los **empuja**: el mismo impulso para todos, proporcional a la cercanía y dividido por su masa; si no alcanza para moverlos a 2,5 m/s, no se mueven.
- **Daño** (jugador y barriles por igual), aparte del que haga después lo que suelta: 125 × cercanía², o sea que pegado al barril mata o casi, a mitad de camino saca 31 y en el borde 0.
- **Jugador:** además lo empuja, según la cercanía.
- **Lo que suelta** son dos datos del barril: la materia que le quedaba adentro y una energía. Otro tipo de barril es otra fila con otro par.
- **Pólvora:** usa la misma explosión, con un radio de 5,6 + 4,76 × √granos: cuentan los que están **amontonados** alrededor del que estalla, no los conectados. Un grano, 10; 64, 43; desde unos 440, los 105 de un barril (lo que sobra estalla después). La fuerza baja con el tamaño, y el agujero es tan grande como cada una. Un reguero fino es una mecha: se quema de a poco, a unas 160 celdas por segundo, y enciende el montón del final. El **sodio** en agua sigue grano por grano, con explosiones de 5 a 8.
- El jugador lanzado por una explosión conserva el envión hasta tocar el piso.
- **La onda** (pedido, 2026-12-26; `App.Waves`): sale del centro y llega a dos veces y media lo que rompe, en un quinto de segundo. Tira todo lo que encuentra en el momento en que lo alcanza: al jugador, a las criaturas según lo que pesan, los cadáveres, los objetos, los disparos en el aire, y levanta polvos y líquidos de la superficie. Se debilita con la distancia, una pared la frena, y **no lastima**.
- **Hasta dónde llega** lo marca un aro de chispas que se frenan juntas en el borde (pedido, 2026-12-27).
- **Cómo se ve** (`game/Blaze.cs`, con una imagen de Noita de referencia): miles de chispas y lenguas de fuego que duran entre una décima y un segundo, y unas bolas encendidas que dejan estela. Es solo dibujo y luz: no quema. Las de frío son celestes y las de uranio, verdes. El destello ilumina la cueva un cuarto de segundo. Sin temblor de cámara ni dibujo de explosión: no se pidieron.

## Armas

Funcionan como las varitas de Noita: el arma pone la energía y el ritmo, y lo que hay en sus **ranuras** decide qué sale (`Sim/Weapons.cs`). Las diferencias acordadas:

- **Siempre disparan en secuencia**, de la primera ranura a la última. No existe la mezcla.
- Se llaman **proyectiles** (lo que se dispara) y **módulos** (los modificadores). Los dos ocupan ranuras.
- El jugador lleva **4 armas**.

Cada arma tiene: energía máxima, carga por segundo, tiempo entre disparos, recarga (al pasar la última ranura), ranuras, ranuras por disparo y dispersión (el cono, en grados; negativa, corrige la que suman las ranuras). **No tiene velocidad**: esa la ponen el proyectil y los módulos. Las seis **base** son una fila de `WeaponType.All` con un rango para cada número, bajos porque salen en los primeros niveles: Reglamentaria (la inicial, siempre igual, con los números medios de la varita inicial de Noita), Ráfaga, Dispersora, Tirador, Batería y Cargador. Lo que no se puede pagar se saltea; las cuatro cargan energía aunque no estén en la mano.

**Tipos y niveles** (pedido, 2026-12-26): 36 armas en seis tipos (`Family`): Equilibradas, Automáticas, Dispersoras, De precisión, Baterías y Cargadoras. Cada una de las seis base es la primera de su tipo, de nivel 1; las otras hacen mejor lo mismo, hasta el **nivel 7**, obras de arte. De **nivel 8** hay tres legendarias, con números fijos, altos en todo y siempre algo en contra: **Rito de sangre** (cada 10 disparos saca 1 de vida), **Diluvio** (dispara 30 juntos y lo tira para atrás) y **Sol muerto** (en la mano no recupera energía). Por ahora cada tipo usa un solo dibujo.

Lo que un arma hace por sí misma, sin gastar ranuras, son datos de su fila: `always` (módulos gratis en cada disparo), `thirst` (qué parte gasta), `blood` (vida cada tantos disparos), `kick` (cuánto lo empuja para atrás), `winds` (arranca lenta y se acelera mientras no se suelta el gatillo) y `sleeps` (solo carga guardada). `Armoury` las prueba.

**Módulo fijo** (pedido, 2026-12-26; el "always cast" de Noita): cualquier arma puede salir con uno. La chance va con su nivel (`Weapon.Chance`): 0,3%, 0,6%, 1%, 2%, 3,3%, 4,6% y 6% del 1 al 7, y 3% las legendarias. No ocupa ranura, no se puede sacar y no gasta energía; el tiempo que suma o resta sí cuenta. Puede ser un modificador, bueno o malo (menos Batería extra, que daría energía sin fin), o un pasivo.

**En el suelo** (`WeaponType.Found`): el 66% son del nivel de armas igual al del juego, 26% uno más y 8% dos más; donde hay un buen botín, un nivel más. Una de cada cien de esas es legendaria.

El **perno de energía** es el proyectil básico de Noita con sus números: 750 a 850 celdas/s, 40 pasos de vuelo (unas 350 celdas), 3 de daño, 5 de energía, hueco de radio 2. Rompe lo que no es más duro que `digs` (`tough` en la tabla): madera y hielo sí; piedra, metal, carbón y cristal no. En Noita la madera es tan dura como la piedra; acá no, por pedido. Raja el vidrio fino como cualquier golpe, empuja objetos, daña barriles, y en un líquido se frena. No prende fuego.

### Las ocho categorías

Son las de Noita (`Part.Sorts`), con cinco o más de cada una. Las tres primeras salen del arma (`Projectile`); las otras cambian lo que sale o cómo (`Module`), salvo cuatro de Utilidad, que son proyectiles.

- **Proyectiles**: vuelan. **Estáticos**: aparecen en la punta del arma y no vuelan (explosión, llamarada, campos, aspiradoras, nubes). **Materia**: sueltan material; los chorros no gastan energía.
- **Modificadores** (67): cambian a los proyectiles de su disparo. **Múltiples** (7): varias ranuras juntas, o en formación (la última formación manda). **Utilidad** (7): sangre por energía, reinicio, disparar desde más lejos o desde el objetivo, muro, plataforma y columna. **Otros** (5): actúan sobre la ranura que sigue o repiten lo que salió. **Pasivos** (5): actúan con el arma en la mano, desde cualquier ranura, sin disparar (`Passives.cs`).

**Qué va con qué** no lo dice la categoría sino los **atributos** de cada proyectil (`Trait`), que se deducen de su fila: vuela, se puede guiar, choca, golpea, se gasta al golpear, rompe. Un módulo solo actúa sobre los que tienen lo que él cambia (`Module.Needs`, `Helps`); a los demás no les hace nada, ni a favor ni en contra, aunque su energía y sus esperas se pagan igual. Por ejemplo, Teledirigido necesita que se pueda guiar: ni el láser ni el rayo ni los campos. En Noita el láser sí se guía; acá no, por pedido. El menú apaga lo que no va con lo que está bajo el puntero.

- **Cada modificador tiene su contraparte** (pedido, 2026-12-28): 20 nuevos con la suya, y la que le faltaba a 12 de los viejos. Uno nuevo se hace siempre con su opuesto y se anota en `Module.Pairs`; la prueba falla si alguno queda solo. Los que son sumas se anulan entre sí. Los íconos que hablan de tiempo son relojes de agujas. Lo que un módulo da y ningún proyectil trae de fábrica está en `Twist`; lo demás, en `Boost`.
- **Los que se encuentran** (`Module.Found`): primero se sortea la categoría, con la proporción de antes (15, 7, 2, 5 y 5), y después cuál. Así, sumar modificadores no hace más raros a los múltiples ni a los pasivos.
- **Agregar gatillo / temporizador**: buscan el próximo proyectil, que sale gratis llevando lo que viene después; los modificadores salteados son del portador. **Duplicar** repite gratis lo que ya salió. **Dividir** dispara la ranura que sigue 2 o 4 veces, gratis y más débil; uno sobre otro se multiplican (tope: 64 por disparo).
- Diferencias nuestras: no hay usos limitados, los campos duran 10 s (en Noita, 2 minutos), los chorros recargan antes, y los escudos frenan explosiones, porque todavía nadie le dispara al jugador.

Hay **95 proyectiles** (`Projectile.Plain`). Los 38 primeros tienen los números de Noita; el nombre original está al lado de cada fila. Un proyectil es solo una fila: cuánto rompe y hasta qué dureza (`hole`, `digs`), daño directo y alrededor, rebotes, gatillo, mecha, y qué suelta al estallar. Los que destrozan roca: Excavador, Excavador ancho, Taladro luminoso (también metal), Misil, Dinamita, Bomba, Agujero negro y, con tiempo, la Bola de ácido.

- **Gatillo y temporizador**: llevan la ranura que sigue y la sueltan donde pegan, o a los 10 pasos. Se encadenan. Lo que llevan tiene su propio estado: los módulos de antes son del portador; los de después, de la carga. La carga no suma espera.
- **Para trabajar el terreno** (pedido, 2026-12-26): 57 nuestros. Lo que le hacen al suelo es un acto (`Act`, en `Sim/Acts.cs`: derretir, sacudir, petrificar, congelar, cristalizar, rellenar, corroer), que mira la tabla de materiales y nunca toca lo que es de un objeto. **Rayos** (`sprays`; calor, lava, frío, ácido, eléctrico, petrificador, cristalizador y constructor): siguen mientras se aprieta, gastan como un chorro y paran en lo primero que esté firme. **Derrumbes** (rocas enteras, `Bodies.Quake`; nada vuelve arena el terreno, pedido 2026-12-27): martillo y carga sísmicos, semilla de derrumbe, topo, bola de demolición, sierra gigante. **Construir:** semilla de roca, bola de tierra, puentes, columna. **Líquidos:** globos, chorros y nubes. **Granadas** de ocho clases, racimo, petardo y mina. `game/GroundTest.cs` prueba qué hace cada uno, y que no haya dos que se vean iguales en vuelo (hoy, el par más parecido difiere en el 40% de los puntos). Cómo se ve cada uno está en `ShotLook.cs`.
- **Todos con gatillo y con temporizador** (pedido, 2026-12-26; `Projectile.Every`): en una sola ranura; cuestan 10 y 20 de energía más, como el módulo. Los hace una regla, así que uno nuevo recibe los suyos. Quedan afuera los que andarían mal: los **chorros** y los **rayos continuos** (60 gotas por segundo, cada una con su disparo, llenan el aire), y el montón de arena, el muro y la plataforma (lo que llevan nacería adentro). Sin gatillo, lo que nunca golpea: los campos, las aspiradoras, la nube y el agujero negro. Sin temporizador, lo que se va antes de tiempo: excavadores, taladro, rayo, explosión y llamarada. De los que salen de a varios (perdigones) solo el primero lleva: si no, cada eslabón de una cadena triplicaría los disparos.
- **Láseres** (`cuts`; por ahora, el Taladro luminoso): están enteros en un paso y borran una franja recta de tres celdas, sin polvo ni astillas. Cortan todo material y parten los objetos, barriles incluidos, que pierden vida por lo que se les saca. A los **actores** (muñecos, y enemigos cuando haya) los atraviesan: los dañan una vez y no los parten. Al jugador su propio láser no le hace nada. Solo el **cristal de energía** los frena.
- **Bajo un líquido** todo lo que vuela avanza al 70% (`Shots.Wet`) y recupera su velocidad al salir. A su paso empuja el líquido hacia la superficie, de donde salta: más cuanto más rápido, más ancho y menos hondo va, y menos si es espeso (`Cells.Plough`). No se pierde líquido. Los láseres, que son instantáneos, lo cortan como a todo.
- **Bomba y dinamita** usan las explosiones del juego (`Blast`), y por eso también lastiman al jugador.

### Cómo se calcula un disparo

Igual que en el `gun.lua` de Noita (`Weapon.Fire`). Todo lo que se saca de las ranuras para un disparo comparte un solo estado:

- Cada ranura cobra su energía al salir: un módulo de 15 con un proyectil de 20 cuestan 35. Lo que no se puede pagar se saltea, y lo que un módulo ya cobró no vuelve.
- Un **módulo** cambia el estado y saca una ranura más, que no cuenta en las "por disparo". Afecta a **todos** los proyectiles de ese disparo: en un arma de a uno, al siguiente; en la Dispersora, a los tres.
- La **velocidad se multiplica** (dos de ×2,5 son ×6,25, con tope ×20). La espera, la recarga y la dispersión **se suman**, y pueden ser negativas. Lo que se suma a la recarga se junta en todos los disparos hasta que toca recargar.
- Un módulo que queda al final **da la vuelta** y toma el primero del arma; después recarga.

Los **modificadores** que le sirven a un proyectil se juntan en un estado (`Boost`) que lo transforma antes de salir (`Projectile.With`). De Noita: Acelerador, Teledirigido (150 celdas) y su versión corta (60), Perforante, Rebotador, Más daño, Disparo pesado, Recarga rápida, Puntería, Más duración, Carga explosiva, Batería extra (devuelve energía), Estela de fuego y de ácido, Doble, Triple y Cuádruple. El **Freno** es nuestro.

Diferencias nuestras: lo que resta daño nunca lo deja en cero, y varios proyectiles juntos siempre abren un poco, para que se vean.

En la sala de pruebas, **Control** cambia entre dibujar y disparar. Disparando, una barra chica abajo pone en la mano un arma nueva de cualquier tipo, con números sorteados. Con Tab, a la derecha, está el **catálogo**: todo lo que hay, por categoría y sin límite. Está en seis páginas. Los iconos son de 40×40, pintados por `taller/iconos/iconos.js` en `art/icons.png` (`node taller/iconos/iconos.mjs`): uno nuevo es una línea con el nombre de su campo. Una versión con gatillo o temporizador usa el de la original con la marca arriba a la derecha. Un clic lo guarda, arrastrar lo pone en su lugar, y el clic derecho sobre lo propio lo saca. Ahí mismo: energía infinita, vaciar la mochila y vaciar el arma.

### Muñeco y números de daño

El **muñeco de prueba** es un objeto prearmado (`Prop.still`): queda donde se lo pone, también en el aire; nada lo mueve ni lo rompe, y lo que se le come vuelve. Todo proyectil se gasta al tocarlo salvo que sea perforante, que lo atraviesa y lo hiere una vez. Es a lo que apunta el teledirigido. La goma lo borra. Si se pone encima del jugador, el jugador se corre.

El daño y la vida son siempre **números enteros**. Si un modificador, la distancia o la velocidad dejan un decimal, se redondea para arriba. Lo que lastima de a poco (ácido, lava, fuego) se dice en puntos por segundo, y las fracciones de cada paso se guardan hasta juntar un punto (`Cells.Due`): 35 por segundo son 35 justos.

Sobre lo que recibe daño (muñecos, barriles y el jugador, aunque sea inmortal) flota un **número** (`Harms.cs`). Mientras entre un golpe y el siguiente pase menos de 1,5 s, es el mismo y va sumando; después sube, se apaga, y el próximo empieza de cero. Lo que un barril pierde solo no se cuenta. Es rojo, de 4 × 6 puntos con una sombra negra debajo (dado con una imagen); los dígitos están dibujados en `Toolbar.Figures`.

## Pantalla

Todo lo que va sobre el juego es del traje: chapas de casco con óxido y remaches, huecos con las cosas adentro, tubos de celdas que se encienden y la letra Nullspeed Dot, hecha por el usuario (`moodboard/font`), punto por punto. Las piezas están en `game/Hud.cs`: se pintan solas al tamaño que haga falta, en puntos como las celdas del juego (2 píxeles desde 1350 de ancho, 3 desde 2250). No hay imágenes que mantener.

- **Arriba a la izquierda:** cuatro armas y cuatro ítems. Debajo de cada arma, su energía (amarillo, como la batería del panel) o su recarga (rojo); debajo de la aspiradora, cuánto tiene y de qué color.
- **Arriba a la derecha** (`game/Vitals.cs`): vida, plasma, la batería del arma que hay en la mano, aire solo cuando falta, y oro. Con menos de 30% la vida late. Debajo, las mejoras y las manchas; al apuntarles con el mouse dicen qué hacen.
- **Sin instrucciones:** no hay textos que expliquen teclas sobre el juego ni en los menús. Están en Opciones, Controles. Solo aparece la tecla E al lado de algo que se puede usar.
- **Lo que hay en el piso** (pedido, 2026-12-27; `Decor.cs`): un módulo proyecta un holograma de su icono; un arma tiene el borde iluminado y un reflejo que la recorre. La ficha de lo que tiene cerca es un 20 % más chica que en el inventario y va arriba del jugador, nunca encima.
- **Inventario (TAB):** suma la mochila, en una fila tan alta como las armas, y la ficha de cada arma. Los nombres van en la letra del traje; lo que hay que leer, en la común.

## Inventario

Con el orden del de Noita (`Sim/Pack.cs` la lógica, `Menu.cs` la pantalla): arriba, **4 armas**, **4 ítems** a mano y la **mochila** de 16 lugares. En la mochila entra todo menos las armas; en las ranuras de un arma, solo proyectiles y módulos. Al soltar algo sobre un lugar ocupado, los dos se intercambian si cada uno puede ir donde estaba el otro.

- **1 a 8** o la rueda eligen qué tiene en la mano: arma o ítem.
- **Tab** abre el menú: aparece la mochila, que cerrado no se ve, y las armas una debajo de otra con sus ranuras, para arrastrar cosas. Un clic sin arrastrar la pone en la mano. El juego no se detiene, y con el menú abierto no se dispara.
- Con el mouse sobre un arma, su **detalle**: en verde lo que es mejor que en la que tiene en la mano, en rojo lo que es peor.
- **E** levanta lo que está cerca: va a los ítems, o a la mochila si no hay lugar. **Clic derecho** tira el ítem de la mano.

La **roca** es el primer ítem: un objeto prearmado de piedra (`Prop.item` dice qué es en el inventario). Al tirarla es un cuerpo como cualquier otro: rompe vidrio, empuja y se puede volver a levantar.

### Aspiradora

Es un ítem con el que se empieza y que no se puede tirar (`game/Vacuum.cs`). Clic: toma polvo de la superficie, grano por grano, en un cono de 78 celdas de largo; no atraviesa paredes. Clic derecho mantenido: suelta todo lo que tiene, mezclado, 720 granos por segundo, en un arco que pasa por el puntero (hasta 320 celdas). En el aire los granos no están en la grilla y no se estorban. Entran 6000 granos. El polvo de oro es uno más: entra, sale, y se cobra al tocarlo.

## Agua

Color medido en una captura del usuario de Noita: verde azulado muy apagado (49, 87, 76), que tapa un 62% de lo que hay atrás; acá, sobre fondo oscuro, casi sin grano. La celda de arriba de todo líquido brilla en trazos cortados que cambian despacio, más en agua y salmuera.

Los demás líquidos también son lisos, casi sin grano. El **congelante** y los dos **ácidos** son los más transparentes: tapan poco lo que tienen adentro (`hides`) pero son los más saturados: cian vivo el congelante, verde lima el ácido (la sangre de Predator) y amarillo ácido el molecular (la del xenomorfo). **Lava** y **mercurio** tienen cuerpo: una textura propia que se lee por lugar y no por celda (`Skin.Flow`), y que se mece despacio entera. La lava, placas de costra oscura con vetas que brillan; el mercurio, ondas anchas y suaves de luz, como metal pulido.

## Texturas de los sólidos

Detalles **chicos**, de unas 4 a 12 celdas, para que hasta la forma más pequeña muestre varios enteros: el material tiene que parecer de eso, no recortado de una pintura grande. Elegidas por el usuario en una lámina de tres tamaños: piedra (piedritas), carbón, hielo y cristal en el más chico; madera (tablas de 12 a 35 × 4 a 6), metal (liso y gastado, sin placas) y vidrio en el intermedio. No llevan nada grande, salvo un cambio de luz casi invisible.

Una por material, de 1024 × 512 celdas (más grande que la sala, así que no se repite), hecha por código al arrancar. El terreno la lee según dónde está la celda; un objeto se lleva su pedazo. Los bordes se aclaran arriba y se oscurecen abajo.

## Luz

Brillan fuego, lo encendido, lava, lo derretido, la electricidad, el cristal según su carga y, apenas, el magnetismo. La luz se frena en lo sólido (el vidrio la deja pasar).

## Oscuridad, linterna y vista

Luz y vista son dos cosas (`game/Sight.cs`): la luz dice qué está iluminado; la vista, qué percibe el jugador.

- **Mira** hacia el mouse si está apuntando, y si no hacia donde camina. **Ve 160°**: completo hasta 38° de cada lado, cada vez menos hasta 66°, y se desvanece a los 81°. De lejos, nada justo arriba ni a la espalda.
- **A menos de 90 celdas nota todo, mire a donde mire** (pedido, 2026-12-26): terreno, criaturas y disparos, también a la espalda, si no hay una pared en el medio. Notar no es mirar: "El que espera" se sigue moviendo ahí.
- Al darse vuelta la luz se apaga y vuelve, no barre por arriba.
- **La vista no tiene alcance, la linterna sí.** Lo que está iluminado se ve a cualquier distancia dentro del ángulo, si nada lo tapa: terreno, objetos, actores y disparos. Lo que no tiene luz se deja de ver entre 300 y 430 celdas. Un disparo brillante es su propia luz; uno opaco (sierra, misil) necesita otra.
- **La linterna** sale del casco, con el mismo rumbo: fuerte hasta 14°, y se pierde a los 54° y a las 440 celdas.
- **Lo que está parado tapa**, por fino que sea; el vidrio no, y unos granos sueltos tampoco. De una pared se ve el borde.
- **Detrás de un borde se ve cada vez menos** (pedido con un dibujo): del 100% en la línea recta baja exponencialmente al 50% a los 18° hacia adentro de la sombra, y de ahí a nada en 11 celdas. También se ven las primeras 11 celdas detrás de una pared fina. Vale para el mapa y para la linterna, no para los actores.
- **Lo que no se conoce es negro.** Se graba todo lo que ve o alumbra la linterna, a cualquier distancia, y alrededor suyo sin mirar; lo visto a medias queda grabado a medias hasta verlo bien.
- **Lo que da luz revela el mapa solo**, lo mire o no y aunque haya una pared: proyectiles brillantes, lámparas, cristales, fuego, metal al rojo, líquidos luminosos, chispas. Se calcula en **nueve pantallas** (3 de ancho por 3 de alto, la del jugador en el medio, hasta donde haya sala): lo de afuera no se dibuja, solo queda grabado. Hoy la sala mide una pantalla de alto; cuando sea más alta ya vale para arriba y abajo (`App.About`).
- **En la superficie es de día** (pedido): se ve todo desde el principio, mire a donde mire, también quien esté ahí. Bajo tierra se apaga entre las 30 y las 150 celdas de hondo, también por las bocas de las cuevas (`Sight.Day`). De día la linterna no se nota.
- **Lo conocido queda a la vista**, más frío y apagado, con todo lo que pasa ahí: objetos, líquidos, fuego, y la luz de la lava o las lámparas. Se guarda con la partida; reiniciar la sala lo olvida.
- **Los actores y lo disparado** se ven solo en línea recta y mientras los mira, aunque estén iluminados y se vea el lugar; de lejos, además, solo si están iluminados. También los tiros propios; la luz de un tiro sí se ve. Lo que provocan al pegar sí se ve. Hoy el único actor es el muñeco de prueba; los que haya después se marcan con `Body.Actor`.
- **Y**, o el botón de la luna, la saca y la pone, para probar.

## El nivel 1

**Forma, por capas** (`game/Level/Map.cs`). Todo sale de una semilla, en una hoja de 1 punto por cada 8 x 8 celdas: 13.824 x 9.728 celdas, algo más de 16 x 20 pantallas (eran 24 hasta el 2026-12-27: se sentía muy grande). Primero el terreno entero, y recién después lo que hay en él:

1. La superficie: dos pantallas y media de cielo, lomas bajas y, en los costados, cerros distintos uno del otro. En el medio, donde empieza.
2. Gusanos de Perlin: galerías largas a lo ancho que ondulan, ramas, y cada tanto una caída por escalones. De la superficie bajan de cuatro a seis bocas en diagonal.
3. Ruido de Perlin: cavernas más anchas que altas.
4. ConvChain (mxgmn, licencia MIT, en `lib/`): rincones y paredes comidas, a partir de un dibujo de muestra nuestro.
5. Los bordes se cierran irregulares y cada cueva suelta se une a la más cercana.
6. Las estructuras (`Rules`: mínimo, chance de cada una de más, a qué profundidad), con `GapX` y `GapY` puntos libres alrededor. Cada una son **formas**: funciones que dicen dónde es hueco, que el mapa mira punto por punto y `Detail` celda por celda.
7. Se recorre como lo haría él: bajar y volver, y llegar a cada estructura. Donde no llega se abre paso o se ponen descansos.

Para ver mapas: `Corefall.exe -batchmode --maps <carpeta> --seed 1 --many 10`. Para jugar uno: `Corefall.exe --seed 7`.

**Lo que hay en cada estructura** (`game/Level/Sites.cs`) se pone la primera vez que entra entera en la ventana, con dados propios: cápsula, mina, nido, puesto, campamento, derrumbe, depósito, laboratorio y la sala del portal. Una nueva es una regla, sus formas en `Map` y un método ahí.

**Decorados** (`game/Decor.cs`, `art/decor`, hechos en `taller/estructuras`): dibujos detrás de quien pasa, que no están en la grilla. Se apoyan o cuelgan por **toda** su base o su raíz (`Furnisher.Feet` y `Tops`: se hunden hasta el punto más bajo del piso o el más alto del techo, y si no hay un lugar bastante parejo, no se ponen). Las explosiones les arrancan pedazos. Se guardan. Armas y módulos se levantan con E (sin lugar, el arma se cambia por la de la mano). Los huevos se abren con un tiro, fuego, una explosión cerca o si los pisa. Las cajas de la Compañía, vagonetas, bolsas y barricadas son objetos de verdad (`Prop.Made`).

**La sala del portal** es de piedra del umbral, que nada rompe. En cada entrada hay un **velo** (`App.Veiled`): él pasa caminando, con lo que lleve o empuje; para las criaturas es una pared, no ven a través, y los disparos terminan ahí de los dos lados. Las criaturas la **evitan sin saber por qué** (`App.Dread`): cerca, todo camino les parece más largo, y ninguna pasea hacia ahí. No cambia lo que hacen al verlo.

**Solo lo cercano en memoria** (`game/Level/Level.cs`, `game/Sim/Window.cs`, `game/Level/World.cs`). La grilla es una ventana de 4096 x 3584 celdas (8 x 7 zonas de 512) que se corre de a una zona. Las zonas que van a entrar se preparan antes, en otros núcleos. De lo que sale solo se guarda, comprimido, lo que no es como lo da el mapa, con sus objetos, sus criaturas y lo que él había visto. Las posiciones en el código siguen siendo las de la ventana: **todo lo que guarde una posición de un paso a otro tiene que correrse en `App.Move`**; las de la física son del mundo y no se tocan. Un objeto cruzado en el borde de la ventana espera ahí con solo las celdas que quedaron adentro, y ninguno despierta antes de que la física conozca el suelo que tiene debajo.

**Las cápsulas de mejora** (pedido, 2026-12-26; `game/Pods.cs`): tres, en la pared del fondo de la sala del portal, que mide de 896 a 1080 celdas de ancho para que entren. Cada una muestra un perk en su pantalla.

- Están cerradas; al acercarse se abren las tres. Con **E** entra en una y las otras dos se cierran para siempre: **uno por nivel**.
- Adentro no se maneja ni nada lo lastima. La cápsula se cierra, un brazo trabaja unos 2,5 segundos detrás del vidrio, recibe el perk y se abre: 4,7 segundos en total (los tiempos, en `Pods`).
- Las compuertas largan **gas**, que es solo dibujo.
- Guardar a la mitad y volver sigue donde estaba. Reiniciar el nivel devuelve lo que ese nivel dio; en el siguiente se conservan todos. Un juego nuevo empieza sin ninguno.

**Los perks** (`Core.Perk`, en `game/Sim/Perks.cs`): 36, la mayoría tomados de los de Noita, con nombres, dibujos y números nuestros. Una fila dice qué hace, qué cuesta y cuántas veces se puede repetir. Lo que le pasa a su cuerpo está en `Player`; el resto, en `game/Better.cs`. `game/PodsTest.cs` prueba cada uno: uno nuevo sin su prueba hace fallar la suite. Los que tiene se ven sobre las barras; con el mouse encima dicen qué hacen.

De los 60 pensados faltan los que necesitan algo que no hay: curarse (Último aliento, Sangre prestada, Oro de sangre, Cartógrafo, Carroñero), morir de verdad (Segundo cuerpo) u otra mecánica propia (escudo, desfase, los dos teletransportes, invisibilidad, patas, estela, injerto, ranuras, batería, retorno, lanza, devolución, opción extra, ojo, radar, pacto y mirada).

**Altares** (pedido, 2026-12-26; `Map.Altars`, `Furnisher.Altar`): de 22 a 28 por nivel, de la piedra del portal, en el piso de las cuevas, donde se llega y fuera de las estructuras. Se reparten a lo ancho y a lo alto: cada uno va lo más lejos posible de los demás. Siete de cada diez son angostos y sostienen un **módulo o proyectil**; los otros, anchos, un **arma**, con las chances de su nivel. Lo que sostienen flota y da luz: dorada si es legendaria o trae un módulo fijo. Se toma con E; el altar queda, apagado. Un arma que se cambia por otra deja la anterior ahí. Son decorado: se pasa por delante, caen si les falta el piso y las explosiones los rompen. En las estructuras el botín sigue en el suelo.

**Hacia dónde está el portal** (pedido, 2026-12-26): un punto blanco gira a 120 celdas del jugador y apunta siempre al anillo; más cerca que eso, queda sobre él. No se puede apagar (`App.Points`).

M muestra el mapa entero (para probar). El portal lleva a otro mapa.

### Las dos últimas capas

`game/Level/Layers.cs`, después de las estructuras y los altares. **Criaturas:** entre 84 y 100 grupos, lejos entre sí y del principio, nunca dentro de una estructura. Cada fila de `Map.Kinds` dice quiénes son, a qué profundidad, cuánto espacio necesitan, en qué piedra hay más y cerca de qué estructura. El 70% de los altares con arma tiene quién lo cuide. **Decoración:** cada fila de `Map.Growths` es algo sin uso que nace del suelo o cuelga del techo, por manchones. Todo aparece una sola vez, cuando su lugar entra en la ventana, fuera de la vista.

**Lo que da luz** (`Map.Glows`): una tercera tabla, con setas, cristales de cuatro colores, hilos de larvas, musgo, sacos, respiraderos abajo del todo y lámparas viejas de la tripulación, según profundidad y piedra. Son islas: nunca dos a menos de media pantalla, y hay zonas enteras sin ninguna.

### Los encuentros

`game/Level/Encounters.cs`. Los lugares chicos entre una estructura y otra, unos 50 por nivel, para que cada una o dos pantallas haya algo. Cada uno es **una fila** de `Map.Encounters`: a qué profundidad, cómo es su terreno (cueva o cuarto, pileta de qué, sellado o no) y qué tiene, pieza por pieza. `Chamber` abre el terreno, `Meet` busca lugar en las cuevas para los que no tienen uno propio y `Furnisher.Meeting` pone lo que dice la fila.

- **Con terreno propio:** lago de aceite, islote en ácido, techo vencido, caja fuerte, las estatuas, cápsula tomada, la veta, fuga de frío, reactor enterrado, obelisco, pozo inundado, jardín, fumarola, bolsa de gas, estante de sodio, la celda.
- **En las cuevas:** ejecución, tumbas, combate, osario, campamento muerto, chatarreros, puesta, medición.

La bolsa de gas y la celda están selladas con tierra: hay que cavar. Las tablas del techo vencido caen con su carga si cae el puntal. El obelisco (`Obelisk.cs`) ocupa una pantalla: despierta a 30 celdas, junta luz 3 segundos y suelta una oleada del abismo, cinco veces; cada una apaga una luz de la espiral de su tableta y mejora la recompensa (tantos módulos como oleadas y un arma de ese nivel), que llega por un portal al terminar o al irse. Despierto es irrompible y convierte en uranio una celda más de radio por segundo, hasta 500; dormido se rompe y vienen tres guardianes de nivel 3 o más. Las mega-estructuras (`Map.Megas`) son una capa aparte: las sortea, las cuenta y agrega hasta que hay dos. Lo que explota, se quema o cae entre la decoración está en `Volatile.cs`, una fila cada uno.

### Lo que se desprende

`game/Falling.cs`. Un decorado que se queda sin piso o sin techo, o que alcanza una explosión, deja de ser decorado. Lo **duro** pasa a ser un objeto como cualquier otro, del material que dice la tabla `Prop.Hard`: rueda, se empuja, lastima a quien le cae encima y se parte si cae fuerte. Lo **blando** (raíces, telas, trapos, musgo) baja despacio y queda en un montón. Lo que tiene algo para llevarse o hace algo (altares, cofres, huevos) cae entero, como antes. Hay 48 a la vez como mucho; lo que pasa de eso o es muy chico es polvo.

### Curarse, reforzar el traje y el oro

En la sala del portal hay una cuarta cápsula, que cura todo y suma 25 de vida máxima, una vez por nivel. Los talleres abandonados (2 a 4 por nivel; 3 o más en uno de cada cinco) tienen una cápsula vieja que suma 15 y no cura. Del otro lado del portal está el dios sin nombre: recibe 200 de oro y cambia las tres mejoras; cada vez pide el doble. Solo antes de elegir una.

## Qué se actualiza y cuándo

`game/Sim/Zones.cs`. La sala va en **bloques** de 64 x 64, cada uno con el rectángulo de lo que se movió (nada más se revisa), y en **zonas** de 512 x 512:

- **Cerca:** las que tocan las 9 pantallas de alrededor del jugador, a lo ancho y a lo alto: siempre.
- **Recién dejadas:** 5 segundos más. Así termina lo que él provocó.
- **Lejos:** por turnos de un segundo, dos zonas a la vez y solo las que tienen algo pendiente. En su turno van a la velocidad de siempre: **por bloques enteros, nunca en cámara lenta**. Fuera de su turno esperan tal cual, con sus objetos y criaturas.

Líquidos y polvos se mueven con varios núcleos, por franjas de 128 celdas (primero las pares, después las impares, con los dados de cada franja aparte para que salga siempre igual). Fuego, gases, electricidad y lo que se desprende van después, de a uno. Las pruebas no usan zonas salvo la suya.

La memoria de lo que no se usa se le devuelve a Windows al empezar (`Program.Slim`). Toda la sala sigue en memoria: guardar zonas en disco (streaming de verdad) recién hace falta con un mundo más grande.

**Modo debug** (F10 y opciones, solapa Debug): `game/Debug.cs`. Cada cosa que se puede ver es una fila de `App.Signs_`; una nueva aparece sola en el menú (y necesita su frase en `texts/en.txt`).

**Movimiento parejo:** el jugador se dibuja entre su posición de antes y la de después del último paso (`App.HeAt`), y él, la ventana y los fondos se ubican al píxel, no por celdas.

## La placa de video

La simulación y lo que él ve los calcula el procesador; el último paso, juntar la sala, los fondos en capas, la oscuridad y las luces, lo hace la placa (`src/Card.cs`, `art/shaders/room.hlsl`) con Direct3D 12. Si no hay placa que pueda, o falla, lo hace el procesador como antes (`Backdrop.Deep` y `Sight.Lay`) y se ve igual. **Quien cambie uno cambia el otro**: `--try-input` compara los dos y avisa si se separan. Después de tocar `room.hlsl`: `Corefall.exe --shader art/shaders` (usa el compilador que trae Unity; `--by <carpeta>` para otro) y volver a compilar el juego. Con `-renderer direct3d11` dibuja el procesador.

Las pruebas sin ventana usan siempre el procesador.

**No rehacer lo que no cambió** es lo que más rinde (medido: colorear las celdas pasó de 1,2 ms a 0,1 por cuadro, sin una celda distinta):

- `game/Painted.cs` guarda cada bloque de 64 × 64 ya pintado y lo copia mientras sus celdas sean las mismas; se comparan todas, así que nadie tiene que avisar que cambió algo. Lo que cambia solo (líquido, gas, fuego, calor, carga, objetos, el jugador) se pinta siempre.
- `Glow` vuelve a mirar qué da luz solo en los bloques donde algo cambió, y no calcula nada donde no hay ninguna luz.
- Las imágenes sueltas (el jugador, la luz, los textos) van a la placa por un buffer que se conserva (`Card.Update`), y solo si cambiaron.
- La vista (`Sight`) va de a cuadros de 2 × 2 celdas, y la placa los suaviza.
- El nivel siguiente se arma mientras se juega (`Level.Ready`), en un núcleo solo y con baja prioridad: cruzar el portal lleva unos 90 ms y no 1200.
- `--try-input` controla que lo guardado sea igual a lo pintado de cero (`App.Stale`).

**Panel de rendimiento** (F9, y en las opciones; `game/Meter.cs`): FPS, lo que lleva un cuadro sin contar la espera de la pantalla, el peor del último medio segundo, la simulación, el dibujo, y cuánto se usa de procesador, placa, RAM y VRAM.

## Orden de cada paso

jugador → disparos → fuerzas sobre los objetos (flotar, cargar, explosiones) → choques entre jugador y objetos → Box2D → golpes y roturas → objetos a la grilla (desplazando) → grilla → dibujo

## Anotado para el futuro

- El hielo (o roca) que se forma solo y pasa de 600 celdas queda flotando si se le va el sostén: la búsqueda se rinde ahí (`Reactions.cs`, `Adrift`).

## Código

Motor propio en `engine/`: C# con .NET, SDL3 (ventana, teclado, mouse e imagen) y Box2D. La simulación (`game/Sim`: grilla, reglas, partículas, materiales) no depende de nada de eso. Las armas, el menú y las criaturas se sumaron después; los niveles y los sonidos faltan.

## Cómo se aprueba

**Lado a lado con Noita:** saltar a una pileta, caminar por un charco, volcar arena, cortar una tabla, tirar una caja al agua, prender aceite, echar agua en lava.

**Pruebas automáticas:** zambullirse no pierde ni una celda; caminar no crea partículas; ninguna partícula supera el tope; partir un cuerpo conserva sus píxeles.

## Etapas (probás cada una antes de seguir)

0. Una caja con Box2D en la versión web. Es el riesgo principal y se descarta primero.
1. Grilla con roca, arena, agua y aceite, y un pincel.
2. Jugador y desplazamiento.
3. Madera como cuerpo rígido: flota, se parte.
4. Fuego, humo, lava y vapor.

---

Dos ideas tomadas de proyectos abiertos (sin usar su código): desplazar hacia las celdas recién liberadas, y salpicar solo sobre un umbral.

### El jugador y los objetos

Los choques (`Clash.cs`, `Sim/Down.cs`) salen del punto donde el contorno del objeto lo toca y de cuánto pesa cada uno: los dos se reparten el envión, casi sin rebote. Nada lo trepa.

- **De pie** es bueno frenando: contra un empujón de costado sus piernas cuentan el doble de su peso. A 10 m/s, una caja de 20 lo mueve unas 3 celdas y una de 32, unas 11. Empujado, por un momento casi no hace pie. Contra una pared no cede.
- **En la cabeza**, parado, aguanta hasta una caja de madera de 36 (una masa de 34). Con el jetpack sube con una de 20 o de 32, la grande a la mitad de velocidad.
- **Lo tira al piso** lo que es demasiado: una masa de más de 95 apoyada en él (una bola de piedra de radio 17), o un golpe que las piernas no aguantan (la de 14 a 8 m/s, la de 12 a 14 m/s).
- **En el piso** los objetos le pasan por encima; el terreno, los líquidos, el fuego y las explosiones lo tocan igual, y puede disparar. Lo que tiene encima le saca vida de a poco (ver Golpes). Gatea con A y D, más lento cuanto más peso: media celda por paso sin nada, casi la mitad bajo la bola de 33. Cuando no le queda nada encima y tiene lugar, se levanta solo en medio segundo, aunque siga con la tecla apretada. En un pozo de su ancho sale trepando con la tecla de saltar.
- **En el aire** no es una columna: lo empuja según el peso (a 10 m/s, una caja de 20 le da 4,7 m/s; una de 32, 7,4). Algo pesado se lo lleva hasta el piso y ahí lo aplasta.
- Un piso o un objeto que sube lo levanta, y si sube rápido lo lanza.

## Tono

Un colector de chatarra naufraga en el espacio por no poder pagar combustible y gasta lo último que le queda en acercarse a una señal que no entiende. Horror espacial, con Dead Space de guía: oscuro y serio, contrastes claros, nada muy brillante ni de colores de juguete. Lo monstruoso se insinúa, nunca se muestra entero.

## Fondos y luces

**En capas (parallax), pedido por el usuario:** en la sala alta cada fondo son ocho capas (`Paint/Vistas.cs`, `Backdrop.Layers`), y cada una se mueve una parte de lo que se mueve la vista, a lo ancho y a lo alto: estrellas 2%, luna 5%, montañas 15%, relieve medio 35%, cercano 60%; a lo alto la tierra se mueve más, 50%, 72% y 92%, así **al subir se hunde y queda el vacío con la luna** (pedido, 2026-12-26); bajo tierra, paredes de cueva 30%, 50% y 74%. Cada capa mide lo que hace falta para toda la sala: ninguna se repite, y la luna es una sola. Bajo la superficie de cada columna (`Backdrop.Tops`) lo que hay detrás es cueva, aunque sea un hueco en lo alto de una loma. Pasado su borde, una capa vuelve como en un espejo, y no se estira en rayas. Las lejanas reciben menos luz de la sala. Con Z se ve el mismo encuadre, más chico. Los seis están hechos, con sus mundos, colores y cielos de antes; en los otros cinco, en lugar de la luna van las nubes de gas (y en Asteroide, el cinturón y la señal). Cada mundo tiene sus paredes de cueva, algunas con vetas que brillan apenas. Se pintan con `--layers art/backdrops --only moon`. Las dos láminas viejas quedan para la sala vieja.

**Fondos** (`Backdrop.cs`). Sólo se ven: no cambian nada del juego. Se eligen con F o en la barra, y la elección queda guardada en las opciones. Cada uno es un lugar en el espacio hecho del material de su suelo: el cielo, la tierra lejana en siluetas planas sobre su bruma, y la cercana. Sin huesos, sin objetos gigantes en el cielo y sin volúmenes que parezcan 3D. No usan nada de las texturas del terreno. Lo que se ve es un país entero en perspectiva, como pixel art: relieve propio con caras de arriba y costados pintados aparte, sol bajo con sombras, resplandor de lo que brilla sobre lo que tiene al lado, contornos, paleta corta por mundo, tramado entre tonos y ningún píxel suelto. Más oscuro que lo que se pisa. Se pinta con `game/Paint/Country.cs` (cómo se mira y se dibuja) y `Skies.cs` (cada mundo). Uno nuevo es una fila en `All` y una receta:

- Asteroide: llanura con cráteres, lajas y bloques, montañas al fondo, un cinturón de escombros y la señal.
- Luna gris: algo tapa el sol y sólo se ve su borde (ese cielo, con las agujas, lo aprobó el usuario: no tocar). Debajo, mares de polvo con cráteres escalonados, surcos profundos y tierras altas redondeadas.
- Basalto: columnas de seis lados a distinta altura, con ríos de lava que iluminan lo que pasan y conos encendidos al fondo.
- Luna de hielo: un mar quebrado en placas, grietas con luz adentro y torres de hielo.
- Geoda: un campo de cristales, de agujas a torres; algunos dan luz.
- Desierto de óxido: dunas y mesetas de piedra en capas, cortadas por el viento.

**Materiales** (`art/textures`, recetas en `game/Paint/`). Una imagen de 512 × 512 por material, pintada por capas: relieve, luz desde arriba a la izquierda, suciedad en los huecos, bordes gastados, y lo que vino después (óxido, verdín, rayas). Los bordes se encuentran: puesta una al lado de otra no hay cortes. Se pueden retocar a mano: el juego lee cualquier PNG de ese tamaño. Oscuros, de pocos colores apagados y sucios; se distinguen por el matiz y por cómo están gastados (fracturas, óxido, manchas, vetas), no por el brillo. Nada con borde de caramelo. Los líquidos también tienen textura: los quietos, zonas claras y oscuras que se mueven despacio; los fundidos, una costra que se abre.

**Luces** (`Lamps.cs`). Veinte objetos que alumbran, cada uno con su color, su fuerza y su manera de titilar:

- Techo: tubo, panel, foco industrial, lámpara de mina, guirnalda.
- Pared: aplique enrejado, luz de emergencia, neón, cartel de salida, reflector.
- Piso: baliza de aterrizaje, poste, reflector de obra, celda de plasma.
- Sueltas: farol portátil, barra luminosa.
- Naturales, en cualquier superficie: cristales azules, violetas y ámbar, y hongos. Cuatro formas de cada uno, de distinto tamaño, y ninguna pasa de 15 celdas **de esquina a esquina** (así se miden las cosas cuando se dice un solo número).

**Colocación** (`Planting.cs`), pensada para generar mapas. Se lee hacia dónde mira el terreno en ese punto, la luz se dibuja ya inclinada así, celda por celda, y toda su base tiene que tocar terreno: lo que el suelo tapa se quita y lo que falta se extiende (un cable, unas patas) hasta un límite. Si no se puede, no se genera. Lo que cuelga de un cable cuelga derecho. `Strew` reparte sobre cualquier parte de un mapa: una de cada una y grupos de cristales y hongos. La última parte de la sala es una cueva al azar (`Caves.cs`), otra cada vez que se reinicia.

**Fragilidad.** Aguantan de 3 a 5 de daño y no resisten una caída de más de unas 6 celdas; el farol y la barra, 10 de daño y una caída de unas 85. Mientras están fijas, el jugador pasa por delante sin tocarlas ni chocar, y puede disparar desde ahí sin romper la que tiene al lado; tampoco sienten un roce, y no se sueltan enteras salvo que casi no quede el terreno que las sostiene o que las agarre la mano. Rota, la luz se apaga y pasa a ser un objeto común de su material. Las eléctricas sueltan 1 celda de electricidad; la celda de plasma, 1 de plasma; la lámpara de mina y el farol, 1 de fuego. Los cristales, los hongos y la barra, nada.

**Hongo.** Terreno, polvo y gas. Por ahora es como la madera en todo, salvo que al quemarse suelta gas fungi y al deshacerse deja su polvo. El gas todavía no hace nada propio: sube y se va, y muy denso no deja respirar, como los demás.
