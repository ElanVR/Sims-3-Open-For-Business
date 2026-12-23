# Banco de negocios 0.36.23 — tienda, ropa, peluquería y negocio propio en el juego

Continúa `RESTAURANTE_SALIDA_CLIENTES_0_36_22.md`. Hasta 0.36.22 el banco de pruebas solo cubría el restaurante. Esta ronda amplía el banco al resto del port de Abren Negocios (Open For Business) y corrige lo que encontró.

## Escenarios nuevos del banco (solo laboratorio)
Todos usan las mismas acciones que un jugador (filas del menú circular) y siguen cada visita (`VisitData`) de principio a fin.

| Escenario | Montaje | Qué comprueba |
|---|---|---|
| `shop` | Tienda pública en el solar comunitario libre más cercano: mostrador con caja y dos estanterías con objetos del juego base. | El mod descubre la tienda y genera al cajero. Cuatro NPC con casa propia miran y compran. El Sim activo pulsa «Comprar», paga en caja y se le cobra el precio exacto. Se reponen los artículos agotados. |
| `clothing` | Tienda pública de ropa: tres percheros, un probador y caja. | Los NPC miran, se prueban y pagan la ropa. El jugador no se prueba: su compra abre un diálogo de CAS, que queda como validación nativa. |
| `salon` | Peluquería pública: dos sillones. | Un estilista por sillón; los NPC reciben el servicio y lo pagan. |
| `owned` | Negocio en el solar de la familia activa, registrado con el mismo `Market.Create` que usa el diálogo «Registrar negocio». | El dueño, siempre desde el menú circular: pone el contenido de la estantería a la venta, abre con el cartel y se pone en la caja. Los NPC le compran a él y los ingresos llegan al negocio. |

El veredicto sigue las reglas de TS2:
- quien lleva artículos a la caja los paga;
- nadie se queda atascado en la cola de caja;
- un cliente que termina se va del solar (falla si sigue en él 30 minutos de simulación después);
- al menos un NPC compra o recibe el servicio.

Registro: `SHOP_VISIT_*`, `SHOP_PAID`, `SHOP_CHECKOUT_DONE`, `SHOP_CHECKOUT_STUCK`, `SHOP_LINGER`, `SHOP_LEFT_LOT`, `SHOP_SOLD_OUT`, `SHOP_RESTOCKED`, `SHOP_OWNED_*`, `SHOP_REPORT`.

## Hallazgos de la primera ejecución (`shop`, 0.36.22, ejecución `20261203_143022`)
1. **Empleados comunitarios sin nombre.**
   - Todos los empleados generados de los negocios públicos (cajero, anfitrión, chefs, camarero, estilista) salían con nombre y apellido vacíos.
   - Causa: `Genetics.MakeSim(YoungAdult)` no asigna nombre.
   - En TS2 son vecinos normales con nombre. Corregido (abajo).
2. **El cajero no llegaba a la caja.**
   - `WorkRegister` fallaba en `RouteToObjectOnSurface` sin dejar rastro y se volvía a poner en cola sin fin.
   - El Sim del jugador esperó 60 minutos en la cola. Al agotarse su paciencia, el mod devolvió el artículo.
   - La causa es del montaje del banco: puso la caja en la primera ranura del mostrador, que no es la superficie. En el juego, el modo Comprar la deja en la ranura de superficie (`ContainmentSlotCenterBase`). El banco ya usa esa ranura.
   - Se añade al mod la traza `REGISTER_ROUTE_FAIL` / `REGISTER_CLAIM_REFUSED`, para que un fallo así ya no sea silencioso.
3. **Cliente en coche descartado a mitad de camino (con NRaas GoHere).**
   - Durante el viaje en coche, `VisitCommunityLotEx` (NRaas GoHere) pasa el trayecto a `LeaderGoHereWith` sobre el terreno.
   - `VisitLifecycle.Prune` dejaba de ver una interacción de viaje y anulaba la visita (`arrival_no_longer_queued`).
   - El Sim llegaba igual y se quedaba deambulando por el solar.
   - Corregido (abajo).

## Hallazgos de la segunda ejecución (`shop,clothing,salon,owned`, laboratorio con los cambios de abajo)
4. **Con el mostrador del propio mod nadie podía pagar.**
   - Los empleados ya tienen nombre (Huberto Espantoso, Huenu Tamargo) y el cajero llega a la caja.
   - Pero todos los clientes, el Sim activo incluido, fallan al ir a la caja: `RouteFailed: Customer cannot reach checkout slot`.
   - Causa: los mostradores del mod (club y loft) definían la superficie con un radio libre de 1,5 m en cualquier dirección. El cajero se paraba en el borde de ese radio, por ejemplo en un extremo del mostrador. El punto del cliente se calcula al otro lado de la caja, a 1,53 m del cajero, y caía encima del mostrador.
   - Con un mostrador del juego base no pasa (lo confirmó el usuario en su partida): los mostradores de TS3 se usan desde su ranura de trabajo frontal (`RoutingSlotBase`).
   - El modelo del mostrador del mod ya trae esa misma ranura (su RSLT es igual que el de los mostradores del juego); solo fallaba el script. Corregido (abajo).
5. **Montaje del banco.**
   - Tras `shop` y `clothing` ya no quedaba ningún solar comunitario libre para `salon`, y el solar de casa de la copia ya tenía un negocio, así que `owned` no pudo empezar.
   - Ahora cada escenario de negocio retira al terminar sus objetos y su negocio (`SHOP_TEARDOWN`), y `owned` retira antes el negocio que hubiera en el solar de casa (`SHOP_HOME_BUSINESS_RETIRED`). Solo afecta a la copia desechable.
   - `owned` usa un mostrador del juego base; `shop` y `clothing` siguen usando el del mod. Así quedan cubiertos los dos.
6. **Ropa (NPC).** Mirar percheros, probarse ropa en el probador y el taburete infantil funcionan: todas las etapas de animación terminan (`nativeComplete=True`). El pago falló por el mismo problema del mostrador.

## Tercera ejecución (laboratorio con la corrección del mostrador)
| Escenario | Resultado |
|---|---|
| `shop` | El Sim activo pulsa «Comprar», hace cola 17 min de simulación y paga en caja: cobro exacto de §40. Marco, Sofía y Elena compran y pagan. Los cuatro artículos agotados se reponen. Falla solo por Tomás (punto 7). |
| `clothing` | **PASS.** Sofía (2 prendas), Tomás y Marco compran ropa y pagan; Elena solo mira. |
| `salon` | Los dos estilistas (con nombre) atienden y cobran a todos los clientes que se sientan. Falla porque varios clientes ya atendidos siguen en el solar (punto 8). |
| `owned` | El dueño marca la mercancía (6 de 6) y abre con el cartel, pero se desmaya de sueño antes de llegar a la caja (punto 9). |

7. **Tomás no pudo pagar.** Tres veces seguidas la cola de Tomás rechazó la interacción de pago («Customer queue rejected reserved checkout») y abandonó la compra. A los demás clientes la misma interacción les entró sin problema. Se añade la traza `CHECKOUT_QUEUE_REFUSED`, con el test de la definición, el de la instancia y cada condición del test, para saber qué la rechaza. Recordatorio: en 0.36.21 se vio que, en esta instalación, algún mod que parchea TS3 en tiempo de ejecución hace fallar tests de instancia que en el código de TS3 deberían pasar.
8. **Clientes atendidos que no se van.**
   - Elena: el mod la manda a casa y `LeaveForHome` entra en la cola, pero 30 minutos después está en el solar sin ninguna acción. Se añade `LEAVE_FOR_HOME_END` (resultado, motivo de salida, si llegó a casa) para ver por qué termina.
   - Otros dos esperan con `FollowerMeetUpAtPoint` (el viaje en grupo de TS3: los acompañantes esperan en un punto a que llegue el conductor).
9. **Montaje del banco.**
   - El Sim activo llevaba muchas horas de simulación sin dormir. Ahora cada escenario empieza con sus necesidades repuestas (`BENCH_RESTED`, solo en la copia).
   - Los nombres de mostrador del juego base no existían: los correctos son `counterBaseCountry`, `counterBaseMission`, etc.
   - El solar de casa está girado 5°; el banco ahora coloca los muebles en los ejes cardinales, como el modo Comprar.
   - En la tienda de ropa el cajero tardó en llegar a la caja (`REGISTER_ROUTE_FAIL` tres veces). El probador estaba a 2 m del mostrador y de cara a él; ahora se coloca lejos. `REGISTER_ROUTE_FAIL` añade el plan de ruta a la ranura frontal y el objeto que la bloquea.

## Cuarta ejecución (`20261203_160310`, los 7 escenarios, laboratorio)
| Escenario | Resultado |
|---|---|
| `workbench` | **PASS.** El Sim activo fabrica un ladrillo de juguete (§32), margaritas (§36) y un robot de juguete (§108; con insignia 0 sale defectuoso, como en TS2). Cada producto se cobra y acaba en el inventario de la familia. |
| `shop` | **PASS.** El Sim activo compra y paga en caja. Elena (2), Marco (1) y Tomás (2) compran; Sofía solo mira. 6 agotados, 5 repuestos. Tomás ya no tuvo rechazos de cola (`CHECKOUT_QUEUE_REFUSED` no apareció). |
| `clothing` | **PASS.** Marco (2 prendas) y Elena (1) compran y pagan. El cajero llega a la caja a la primera: ya no hay `REGISTER_ROUTE_FAIL`. |
| `salon` | **PASS.** Los dos estilistas atienden y cobran a 4 clientes. Todos los liberados se van en coche con `LeaveForHome` (`LEAVE_FOR_HOME_END; ok=True; atHome=True`). |
| `owned` | El dueño marca 6 de 6, abre, va a la caja (mostrador del juego base) y cobra 3 ventas: §555 de ingresos que llegan a la familia. Falla por Elena (punto 10). |
| `ticket` | No llega a empezar: la máquina de boletos queda apagada (punto 11). |
| `pets` | Marco y Elena compran una mascota cada uno; el cajero cobra y las vitrinas se reponen (2 de 2). Falla porque los tres clientes se quedan en el solar (punto 12). |

10. **El dueño deja la caja tras una reacción de TS3.**
    - A media sesión, una reacción autónoma de TS3 (`ReactionInteraction`, prioridad alta) cancela «Ser personal de caja» con `HigherPriorityNext`. El dueño se queda de pie sin hacer nada, y Elena espera en la fila 58 minutos hasta agotar su paciencia y devolver el artículo.
    - En TS3, `InteractionQueue.ConsiderReenqueing` solo reanuda acciones interrumpibles según su tuning, y «Ser personal de caja» no tiene tuning. En TS2 el dueño sigue en la caja hasta que el jugador lo para.
    - Corregido (abajo). A los empleados ya los vuelve a mandar a la caja `BusinessSession`.
11. **Recinto: falta un paso del jugador en el montaje.** La Electrón-Ticket de TS3 se coloca apagada y el mod hace que el cobro de entrada siga a la máquina. El jugador tiene que pulsar «Activar cobro de entrada» en ella. El banco no lo hacía; ahora lo pulsa desde el menú circular. No es un fallo del mod.
12. **Mascotas: clientes sin casa.** Cada escenario creaba una familia de clientes nueva en un solar residencial libre; en el sexto no quedaba ninguno (`home=0`) y el mod no puede mandar a casa a quien no tiene casa (`VISIT_SEND_HOME_SKIPPED; home=False`). Ahora el banco usa una sola familia de clientes en todos los escenarios. No es un fallo del mod.
13. **Paraguas.** Con lluvia, el primer intento de cobro de algunos clientes falla con «Una mano necesaria para pagar está ocupada»: el cliente llega a la caja con el paraguas abierto en la mano izquierda. El segundo intento sí cobra, pero cuesta unos minutos. TS2 no tiene paraguas. Corregido (abajo).

Los `ScriptError` de NRaas ErrorTrap de esta ejecución son el informe de referencias de siempre, igual en todas las ejecuciones; no hay excepciones del mod.

## Quinta ejecución (`20261203_191758`, `owned,ticket,pets`, laboratorio con los puntos 10–13)
Un intento anterior (`20261203_170606`) no llegó a ninguna etapa: TS3 arrancó pero se quedó colgado antes de BOOT, y el runner lo cerró al agotar el tiempo. La producción se restauró sola. No es un resultado del mod.

| Escenario | Resultado |
|---|---|
| `owned` | **PASS.** El dueño atiende sin dejar la caja; Sofía, Marco y Tomás (2 artículos) pagan: 4 ventas, §250. Elena no pudo pagar (punto 14). |
| `ticket` | No llega a empezar: el banco pulsó el cartel antes de que el mod le añadiera sus acciones (punto 15). |
| `pets` | Marco se va con una mascota en la cesta sin pagarla; el mod la devuelve a la vitrina (punto 16). |

14. **Un cliente que ya pagó tapaba la caja.** Marco pagó y se quedó de pie justo en el punto de pago jugando a la pelota con Sofía (una interacción social autónoma de TS3). Elena, la siguiente de la fila, no podía llegar a ese punto (`RouteFailed: Customer cannot reach checkout slot`) y se fue sin pagar. En TS2 quien paga se aparta de la caja. Corregido (abajo).
15. **Montaje del banco.** Al reutilizar la familia de clientes, el banco pulsó el cartel en el mismo instante en que lo creó, antes de que el mod le añadiera sus acciones en su siguiente ciclo. Ahora reintenta durante unos segundos, tanto en `ticket` como en `owned`. No es un fallo del mod.
16. **Montaje del banco: viaje en grupo de TS3.** Los cuatro clientes eran una sola familia. Cuando Elena se fue en coche a casa, TS3 se llevó con ella al resto de la familia que estaba en el solar (`FollowerMeetUpAtPoint`), y Marco soltó la compra a medias. Es lo mismo que dejaba a clientes esperando en la peluquería en la tercera ejecución. En TS2 cada cliente es un vecino distinto: ahora el banco usa tres familias (Elena con su hija Sofía, Marco y Tomás), creadas una vez y reutilizadas en todos los escenarios. El mod se comporta bien: devuelve el artículo de la cesta a su sitio.

## Sexta ejecución (`shop,owned,ticket,pets`, laboratorio con los puntos 14–16)
| Escenario | Resultado |
|---|---|
| `shop` | El Sim activo compra y paga. Elena paga. Marco estaba pagando cuando se agotó el tiempo del escenario (estuvo 8 horas de simulación mirando antes de ir a la caja). Tomás no pudo pagar (punto 17). |
| `owned` | No llegó a empezar: el banco pulsó la estantería antes de que el mod le añadiera sus acciones (punto 18). |
| `ticket` | **PASS.** El dueño abre con el cartel y activa el cobro en la máquina. Los 4 NPC compran el boleto en la máquina y se les cobra por hora (§1/h, el valor de un solar vacío): §14 de ingresos, ningún rechazo. |

17. **Zombis.** Por fin salió la causa de los rechazos de Tomás (`CHECKOUT_QUEUE_REFUSED`): `definitionTest=Special_IsZombieForbidden`. Tomás se había convertido en zombi (luna llena de TS3). TS3 prohíbe a los zombis las interacciones con otro Sim que no estén marcadas como permitidas, y el pago del mod es una interacción con el cajero, igual que el `BuyWithRegister` de TS3 del que hereda. En TS2 un zombi compra y paga como cualquiera. **Adaptación aprobada por el usuario:** el pago (`Checkout`) y las acciones de cliente del restaurante (`RestaurantPeerAction`: recibir en el podio, pedir) se marcan como permitidas para zombis (`IZombieAllowedDefinition`).
18. **Montaje del banco.** Igual que el punto 15, pero con la estantería: ahora el dueño empieza 5 segundos después del montaje, como haría un jugador.
19. **Mascotas: el cliente con una mascota elegida no iba a pagar.** En `pets`, Marco y Tomás metieron una mascota en la cesta y siguieron mirando unas 8 horas de simulación hasta que se acabó el escenario. Causa:
    - la vitrina rechaza a un cliente que aún tiene una mascota sin pagar (`PetShopBrowse`: `PET_BROWSE_RESULT result=capacity_or_visit`);
    - ese rechazo no cuenta como una decisión de compra, y el medidor de compra del cliente solo sube con decisiones; el cliente se va a la caja cuando ese medidor llega a 100;
    - el cliente seguía eligiendo las vitrinas, así que el medidor no subía nunca.
    En TS2 (`2014`/`2015`, investigación de los paquetes originales) el NPC recibe en la vitrina una ficha de compra que va a su bolsa normal, y la vitrina se vacía hasta que se reponga. Nada le impide seguir mirando la otra vitrina u otros artículos; cada decisión sube su medidor, y al llenarse va a pagar. Solo lo limita la capacidad nativa de su familia. El rechazo por «cesta sin pagar» era una regla del mod pensada para los servicios (peluquería, mesa), no de TS2. Corregido (abajo). Puede ser también la causa de las 8 horas de Marco en `shop`: se comprueba en la séptima ejecución.

## Séptima ejecución (`20261203_203930`, `shop,owned,pets`, laboratorio con los puntos 17–19, primera versión del punto 19)
**PASS 3/3.** Producción restaurada y verificada con su SHA.

| Escenario | Resultado |
|---|---|
| `shop` | El Sim activo compra y paga. Los 4 NPC compran y pagan (4/4). 5 artículos agotados, 3 repuestos. |
| `owned` | El dueño atiende la caja todo el rato (vuelve tras las reacciones de TS3, `REGISTER_RESUME_QUEUED`). Marco (2 artículos) y Tomás pagan. Elena y Sofía no (puntos 20 y 21). |
| `pets` | Marco y Tomás meten una mascota en la bolsa y la pagan en caja (punto 19 resuelto). Elena solo mira. |

20. **Elena se cansa de esperar en la fila.** Era la tercera de la fila, detrás de dos clientes que pagaban 2 y 4 artículos (unos 25–35 minutos de simulación cada uno con un cajero novato). A los 50 minutos se le acaba la paciencia (`BAG_QUEUE_EXPIRED`), deja la cesta y se va a casa. Es la paciencia de la fila de TS2: no se cambia.
21. **Sofía (niña) no podía pagar: el paraguas.** Había cerrado el paraguas en la fila (punto de 0.36.23), pero llovía, y TS3 lo vuelve a abrir al caminar hasta el punto de pago. Pagar necesita la mano izquierda: `AnimationFailed: Una mano necesaria para pagar está ocupada`. Luego TS3 se la llevó con su madre (`FollowParent`), que se iba a casa. Corregido (abajo): el cliente cierra el paraguas también al llegar al punto de pago.

Los `ScriptError` de la ejecución son los avisos de referencia de NRaas ErrorTrap (objetos fuera del mundo de la partida de prueba) y las marcas de progreso del banco, como en las ejecuciones anteriores.

## Octava ejecución (`20261203_213900`, `owned,pets`, versión final de 0.36.23)
**PASS 2/2.** El primer arranque de TS3 falló con el aviso «No se puede iniciar el juego» y el runner lo reintentó solo (no es del mod). Producción restaurada y partida base sin cambios.

| Escenario | Resultado |
|---|---|
| `owned` | Los 4 NPC pagan (4/4), Sofía incluida: cierra el paraguas al llegar al punto de pago (`CHECKOUT_UMBRELLA_FOLDED`) y paga con la animación de niño. Ingresos §765 para la familia del dueño. Ningún pago fallido. |
| `pets` | Marco y Tomás meten una mascota en la bolsa (§399), siguen mirando la vitrina repuesta sin que los rechace, como en TS2, y pagan en caja. Elena y Sofía solo miran. |

## Escenarios añadidos para el resto del port
- `ticket`: recinto con Electrón-Ticket en el solar de casa (negocio de tipo recinto, máquina y cartel). El dueño abre; los NPC compran el boleto en la máquina y se les cobra por hora. Veredicto: al menos un NPC con boleto y los ingresos suben.
- `pets` (requiere ¡Vaya fauna!): tienda pública con las vitrinas de gato y de perro y caja. Los NPC compran con la ficha y pagan en caja. La compra del jugador abre el selector de mascota: validación nativa.
- `workbench`: mesas de juguetes, flores y robots en el solar de casa. El Sim activo fabrica un producto en cada una desde el menú circular: paga el coste, trabaja y lo guarda. Usa la ruta de pedido asignado del mod, que reutiliza un nombre guardado y no abre los dos cuadros de texto de nombre y descripción (esos cuadros quedan como validación nativa).

## Cambios del mod (0.36.23)
- `CommunityStaff.Name`: un empleado generado sin nombre recibe un nombre y un apellido aleatorios del mundo (`SimUtils.GetRandomGivenName` / `GetRandomFamilyName`).
  - Se aplica al crearlo y también a los empleados sin nombre de partidas existentes.
  - Nunca cambia un nombre que ya existe.
- `VisitLifecycle.Prune`: si el cliente ya empezó el viaje y va en coche, o con `LeaderGoHereWith` / `Terrain.GoHere`, conserva la visita durante 180 minutos de simulación desde la admisión.
- `ShopCounter.Surface` (mostradores del mod, club y loft): la superficie se usa desde la ranura de trabajo frontal (`RoutingSlotBase`, o `RoutingSlotCorner` en las esquinas) y su versión infantil, como cualquier mostrador de TS3. Antes era un radio libre de 1,5 m. Siguen sin ser superficie de cocina.
- `Checkout.Dispatch`: si la cola del cliente rechaza el pago, registra `CHECKOUT_QUEUE_REFUSED` con el detalle del test. El comportamiento no cambia.
- `LeaveForHome.Run`: registra `LEAVE_FOR_HOME_END` al terminar. El comportamiento no cambia.
- `WorkRegister.Run`: registra en el log por qué el cajero no empieza su turno (`REGISTER_CLAIM_REFUSED`, `REGISTER_ROUTE_FAIL`). El comportamiento no cambia en esto.
- `WorkRegister` (dueño): si una acción autónoma de prioridad alta (una reacción de TS3) cancela su turno en la caja, el turno se vuelve a poner en la cola detrás de esa acción (`REGISTER_RESUME_QUEUED`). Así el dueño vuelve a la caja, como en TS2.
  - Si el jugador cancela el turno o le manda otra cosa, no se reanuda.
  - Si la cola de TS3 lo interrumpe para adelantar otra acción (`InterruptionRequested`), se usa el mecanismo propio de TS3 (`ShouldReenque`).
  - No afecta a los empleados.
- `Checkout.Definition` y `RestaurantPeerAction.Definition`: permitidas para zombis (`IZombieAllowedDefinition`, solo con `GAME`), como en TS2. Adaptación aprobada por el usuario.
- `CheckoutCycle.Release`: un NPC que acaba de pagar se aparta del punto de pago 1,5–3 m con la ruta nativa de TS3 (`Sim.RouteAway`), como en TS2. El Sim del jugador no se mueve solo.
- `RefusalDetail` (diagnóstico de `CHECKOUT_QUEUE_REFUSED`) y `StepAway` solo se compilan con `GAME`; la suite `CheckoutRebuildTests` compila `Checkout.cs` con dobles de prueba.
- `PetShopBrowse` (NPC): la vitrina ya no rechaza a un cliente por llevar algo sin pagar (`MixedBusiness.CanBrowsePets`), como en TS2. Sigue rechazándolo si está cenando, en la fila de la caja o con la visita terminada, o si su familia no puede quedarse con otra mascota, contando las que ya lleva en la bolsa (`PetShop.CanNpcBuy`). La compra directa del Sim del jugador no cambia.
- `CustomerBehaviour.Think`: el cliente no elige una vitrina de mascotas que lo va a rechazar por esas razones. Si no queda nada más que mirar y lleva algo en la cesta, va a la caja, como en cualquier tienda del mod.
- `WaitForCheckout`: el cliente que está primero en la fila cierra el paraguas con la salida nativa de TS3 (`StopHoldingUmbrella`, `CHECKOUT_UMBRELLA_FOLDED`). Así tiene la mano libre para pagar.
- `Checkout` (comprador): al llegar al punto de pago vuelve a cerrar el paraguas, porque TS3 lo abre otra vez en la ruta si llueve (solo con `GAME`).

## Paquete
- Base: 0.36.22 exacta (`49ee10fe…`). Solo cambia la DLL (0.36.23.0); el resto de los 8175 recursos queda idéntico byte a byte.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `92764127465c9b9a2601cf8c7d8e2951e200a532e2bfbb36a83c3c327b9741d4`.
- Instalada con TS3 cerrado. Respaldo: 0.36.22. Partidas sin cambios.

## Pendiente de esta ronda: validación nativa con el jugador
El banco no puede abrir ni contestar los cuadros de diálogo de TS3, así que estos pasos se comprueban jugando:
- Ropa y peluquería: el Sim del jugador abre Crear un Sim desde el probador o la silla, elige y paga.
- Mascotas: «Comprar» en la vitrina con el Sim del jugador abre el selector (especie, raza, sexo, nombre); la mascota llega a su familia y se cobra.
- Mesas de trabajo: los cuadros de nombre y descripción del producto al fabricar desde el menú.
- Contratación: el cuadro de contratar empleados y su sueldo.
- Recorrido general en una partida normal (no la de prueba): abrir un negocio propio, atender la caja y ver llegar la recaudación.
