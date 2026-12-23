# Restaurante 0.36.21 — el cliente liberado se va del solar, como en TS2

Continúa `RESTAURANTE_PLATO_RESERVADO_0_36_20.md`.

## Qué mostró el banco con 0.36.20 (ejecución `20261203_112822`)
- El plato reservado y la recogida ya funcionan.
- Todos los NPC liberados (los que pagan y los que se van de la cola) registran `VISIT_SEND_HOME; queued=False`.
- `BusinessSession.Remove` crea el `GoHome` nativo de TS3, pero `InteractionQueue.Add` lo pasa por su test (`InsertInteraction` → `InteractionInstance.Test`) y TS3 lo rechaza. No entra en la cola.
- Resultado: los clientes se quedan en el solar.
  - El reclutador del mod volvió a admitir a Dario y a Ana como grupos nuevos (6 y 7).
  - El grupo 6 seguía esperando la comida al terminar el escenario.

## Cómo lo hace TS2
El cliente que paga, o que deja la cola del podio al agotar la espera, se va del solar. No se queda a comer otra vez ni vuelve a hacer cola.

## Por qué TS3 rechaza el `GoHome`
La cadena de test de `InteractionDefinition<,,>.Test` es:
1. Comprobaciones de tuning (`DisallowUserDirected`, etc.).
2. `Autonomy.CheckAvailability` (edad, motivos, rasgos, solar).
3. `InteractionDefinitionUtilities.CommonTests` (fuego, parto, habitación).
4. `MetaInteractionDefinitionUtilities.SpecialCaseTests` (alquiler, interacciones desactivadas).
5. `GoHome.Definition.Test`.
6. `Autonomy.CheckAvailabilityTooltip`, que con `StressExit` en el tuning rechaza al Sim «demasiado estresado» (`Tuning_TooStressed`) si sus motivos están bajos.

`GoHome.Definition.Test` con `isAutonomous=false` pasa para un NPC que no está en su solar de casa. La causa más probable es el paso 2 o el 6: los clientes liberados tienen hambre (Dario no llegó a comer) o motivos bajos tras la cena. El test exacto no se registraba.

## Cambio (`BusinessSession.Remove` → `LeaveForHome.Send`)
1. Se crea el `GoHome` nativo y se ejecuta su test antes de añadirlo. `VISIT_SEND_HOME` registra el `InteractionTestResult` exacto (`test=`) y si se usó la salida de respaldo (`fallback=`).
2. Si el test pasa, entra el `GoHome` nativo, como antes.
3. Si TS3 lo rechaza **solo por tuning de motivos, ánimo o estrés** (`Tuning_TooStressed`, `Tuning_MotiveTooLow/High`, `Tuning_Mood*`), entra `LeaveForHome`:
   - Es una subclase de `GoHome` con una definición propia sin tuning (`[DoesntRequireTuning]`).
   - Ejecuta exactamente el mismo `GoHome.Run` (coche, taxi, a pie).
   - Siguen aplicándose las comprobaciones comunes de TS3 que no vienen del tuning: fuego, parto, habitación en niebla, actuación, etc.
   - Su test exige que el destino sea el solar de casa del Sim, que no esté ya en casa, que no sea seleccionable y que no vaya en el tren flotante.
   - Usa el mismo nombre que el `GoHome` nativo.
4. Cualquier otro rechazo solo se registra. No se fuerza la salida.

`LeaveForHome` hereda de `GoHome`, así que lo que ya reconocía un `GoHome` en la cola sigue funcionando:
- `RemoveGoHomeInteractions` de TS3;
- `BusinessUseRules` (último dueño);
- el banco (`SERVICE_DEPARTURE`).

`CustomerDeparture` no lo aplaza, porque es una acción del propio mod.

## Banco
- `SERVICE_DEPARTURE` registra, al final, para cada NPC liberado si sigue en el solar y si tiene un `GoHome` en la cola.
- El veredicto falla si algún NPC liberado se queda 30 minutos de simulación en el solar (`lingered=`), porque en TS2 se va.

## Paquete
- Base: 0.36.20 exacta (`37a84cb2…`).
- Solo cambia la DLL (0.36.21.0). Fuentes cambiadas: `Bootstrap.cs` y `BusinessSession.cs`.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `90c57723bb3a432f1cf42032f2acbdd03878200e59bf0f53fd7373c93daf2b2d`.
- Instalada con TS3 cerrado. Respaldo: 0.36.20.

## Banco con 0.36.21 (ejecución `20261203_120035`)
- El jugador, su acompañante y **todos** los grupos NPC comen y pagan (`npcFed=6/6`). La producción se restauró sola y la partida base quedó sin cambios.
- **La hipótesis era errónea:** todos los `VISIT_SEND_HOME` dicen `test=Pass; fallback=False; queued=False`. El test nativo de `GoHome` **pasa**, y aun así `InteractionQueue.Add` lo rechaza. Como no era un rechazo por tuning, la salida de respaldo no se usó.
- Los 4 NPC liberados siguen en el solar (`lingered=Carla, Dario, Ana, Bruno`), haciendo sociales autónomas. Ana y Carla volvieron a entrar como grupos nuevos (7 y 6).
- En el código decompilado de TS3, `Add` solo devuelve `false` si falla `InteractionInstance.Test()`, que llama al mismo test. En el juego hay mods de script que parchean métodos de TS3 en tiempo de ejecución (`ts3fixes`: más de 140 ganchos, entre ellos `GoHome.Run` y el test de las definiciones meta con destino `Lot`). Probablemente por eso el resultado difiere. Se corrige en 0.36.22: `RESTAURANTE_SALIDA_CLIENTES_0_36_22.md`.

## Límites
- Solo se evita el rechazo por tuning de motivos, ánimo o estrés. Si el banco muestra otro `test=`, se estudiará aparte.
- No hay recuperación si un plato reservado se pierde de otro modo (en TS2 no puede pasar).
