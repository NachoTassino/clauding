# Criaturas nuevas: plan

32 aprobadas el 2026-12-28. Quedaron afuera AB1, AB5, AB7, AB9, AB10, PL6, MA6 y MA10. AB4 pasa a nivel 4 y AB6 a nivel 3.

## 1. Lo que hace falta antes

| Qué | Para quién | Dónde |
|---|---|---|
| **Clase de daño** en cada golpe: disparo, explosión, calor, ácido, electricidad, frío, plasma. Inmune (`proof`), resiste la mitad (`tough`), recibe más (`weak`) | Máquinas, AB2, AB3, AB6, AB8, PL1 | `ActorTypes.cs`, `Actors.Hurt`, `Feels`, `Struck` |
| **Bando propio** de cada una, no solo de su tipo: una puede volverse contra todos | CO6, CO8, CO10 | `Actor.wild`, `Actors.Foes` |
| **Frente que frena** disparos y explosiones | CO2, MA7 | `Actors.Fronted` |
| **Compañeras atadas** (de quién es, qué pasa si muere) | CO6, MA4, AB6 | `Actor.kin` |
| **Levantar muertos**, propios o convertidos en otra cosa | CO3, PL4, PL8, PL10 | `Actors.Wakes` |
| **Pasar a ser otra** con la vida que le queda | CO10, PL8 | `ActorType.becomes` |
| **Atravesar roca** al moverse | AB6 | `ActorType.phases` |
| **Falsas**: se ven y no son nada | PL9 | `Actor.ghost` |
| **Recordar al jugador**: dónde estuvo y qué disparó | AB4 | `Actors.past` |
| **Gravedad al revés** para él y los objetos | AB8 | `Player.Upside` |
| **Prenderse a él** | PL2 | `Actor.on` |

Cada una se prueba sola antes de sumar criaturas. Se guarda con la partida lo que no se puede volver a deducir (bando, dueño, armadura, si ya se levantó).

## 2. Orden

1. Base de arriba, con sus pruebas.
2. Comportamientos: Compañía, Abismo, Plaga, Máquinas.
3. Modelos, piezas al morir, textos en los dos idiomas.
4. Dónde aparecen, fichas, pruebas de lo que cambió, ejecutable.

## 3. Las criaturas

| | id | Nivel | Qué la hace distinta |
|---|---|---|---|
| CO1 | `cabo` | 2 | cerca de él los suyos apuntan y disparan mejor; si cae, huyen |
| CO2 | `escudero` | 2 | el escudo frena lo que viene de frente, menos a los pies |
| CO3 | `medico` | 2 | levanta a los caídos, una vez a cada uno |
| CO4 | `zapador` | 2 | si no te ve, vuela la pared que los separa |
| CO5 | `asalto` | 3 | vuela; de a tres, cada uno por su lado |
| CO6 | `adiestrador` | 3 | lleva atado a `sabueso_bozal`; suelto, ataca a todos |
| CO7 | `portador` | 3 | desvía disparos hasta que se agota; a veces salta de lugar |
| CO8 | `fusilero_grieta` | 3 | su rayo atraviesa paredes; cada cuatro abre una grieta |
| CO9 | `gravitador` | 3 | levanta objetos y los tira; a veces le falla |
| CO10 | `coronel` | 5 | pide refuerzos; malherido pasa a ser `coronel_ojo`, contra todos |
| AB2 | `ausente` | 3 | inmune a disparos |
| AB3 | `geometria` | 3 | inmune a lo último que la lastimó |
| AB4 | `eco` | 4 | repite lo que hiciste hace cuatro segundos, disparos incluidos |
| AB6 | `nudo` | 3 | atraviesa la roca; lo que le cortan (`nudo_cabo`) sigue con él |
| AB8 | `luna` | 4 | cerca de ella se cae para arriba |
| PL1 | `enjambre` | 1 | los disparos casi no le hacen nada; el fuego sí |
| PL2 | `garrapata` | 1 | se prende y chupa; se saca con patada o agua |
| PL3 | `esporado` | 1 | su nube marea |
| PL4 | `vector` | 2 | el humano que mata se levanta infectado |
| PL5 | `sembrador` | 2 | huye y deja huevos |
| PL7 | `senuelo` | 3 | parece un muerto con un arma |
| PL8 | `heredero` | 3 | al morir sale `gusano`, que busca otro cuerpo |
| PL9 | `fabulador` | 3 | hace ver enemigos que no están |
| PL10 | `conclave` | 4 | envenena cerca y levanta muertos |
| MA1 | `rodador` | 1 | embiste; contra la pared queda abierto |
| MA2 | `reparador` | 1 | arregla a las otras |
| MA3 | `cangrejo` | 2 | se pone de armadura el metal que encuentra; el imán se la saca |
| MA4 | `bobina` | 2 | de a dos, con un arco entre ellas |
| MA5 | `ponedora` | 2 | suelta minas desde el techo |
| MA7 | `compactador` | 3 | aplasta; solo se la lastima por atrás |
| MA8 | `nodo` | 3 | protege a las máquinas de alrededor |
| MA9 | `reactor_andante` | 4 | más herida, más rápida; estalla enorme, con aviso |

Las ocho máquinas resisten disparos y explosiones, son débiles a electricidad y plasma, y estallan al morir.

## 4. Decisiones

- **Las de antes siguen las mismas reglas** (pedido, 2026-12-28). Máquinas: aguantan disparos y explosiones, son débiles a electricidad y plasma, estallan. A lo que cada una es inmune, lo es también como disparo. Abismo: casi todas inmunes a algo (coro, explosiones; espejo y ojo, plasma y láser; leviatán, ácido; el que espera, frío; catedral, fuego y ácido). Plaga: los infectados, la madre y el cónclave contagian a los humanos que matan; ácaros, acechadores, ciempiés, escupidor y madre envenenan. Compañía: el verdugo manda como el cabo, y las patrullas pueden traer uno.
- **Aparecen en el nivel 1** las de nivel 1 a 3, con la misma cantidad de grupos que antes. Las de nivel 4 y 5 quedan para los próximos mapas, como ya pasaba, salvo las del abismo, que también salen en las oleadas del obelisco.
