# Restaurante 0.36.22 — el cliente liberado se va aunque la cola rechace el GoHome nativo

Continúa `RESTAURANTE_SALIDA_CLIENTES_0_36_21.md`.

## Qué mostró el banco con 0.36.21 (ejecución `20261203_120035`)
- Todo el servicio funciona: jugador, acompañante y 6 de 6 grupos NPC comen y pagan.
- Ningún cliente liberado se va. `VISIT_SEND_HOME` da `test=Pass; queued=False` en todos:
  - el test de `GoHome` de TS3 permite la salida;
  - `InteractionQueue.Add` rechaza la misma instancia.
- Por tanto no era un rechazo por necesidades o estrés, y la salida de respaldo de 0.36.21 no llegó a usarse.

## Causa probable
- En el código decompilado de TS3, `Add` → `InsertInteraction` solo devuelve `false` si falla `InteractionInstance.Test()`, que repite el mismo test.
- En la instalación hay mods de script que parchean métodos de TS3 en tiempo de ejecución. `ts3fixes` instala más de 140 ganchos, entre ellos:
  - `GoHome.Run` (atajo de «volver a casa sin que nadie lo vea»);
  - el test de las definiciones meta con destino `Lot`, como `GoHome.Definition`.
- También están NRaas StoryProgression, Overwatch y GoHere.
- El punto exacto se confirma con el registro nuevo (abajo).

## Cambio (`LeaveForHome.Send`)
1. Como antes, se ejecuta el test de la definición nativa (`test=`).
2. Nuevo: se ejecuta también el test de la instancia (`instanceTest=`), que es lo que llama la cola.
3. Si el test pasa y `Add` acepta el `GoHome` nativo: `native=queued`.
4. Si TS3 lo rechaza por otra cosa que no sea tuning de motivos, ánimo o estrés: `native=refused`. No se fuerza la salida.
5. En los otros dos casos, entra `LeaveForHome`:
   - TS3 lo rechaza por tuning de motivos, ánimo o estrés (0.36.21);
   - nuevo: TS3 lo permite, pero la cola lo rechaza.

   `LeaveForHome` ejecuta el mismo `GoHome.Run`. Siguen aplicándose las comprobaciones comunes de TS3 que no vienen del tuning: fuego, parto, etc.
6. El registro añade:
   - `afterAdd=`: el test de la instancia nativa, repetido después del `Add` fallido;
   - `ownTest=`: el test de `LeaveForHome`;
   - `own=`: si `LeaveForHome` entró en la cola.

## Banco
- Igual que en 0.36.21: el veredicto falla si un NPC liberado se queda 30 minutos de simulación en el solar.
- `SERVICE_DEPARTURE` indica, al final, si cada NPC liberado sigue en el solar y si tiene un `GoHome` en la cola.

## Banco con 0.36.22
| Ejecución | Resultado |
|---|---|
| `20261203_134802` | Todo `VISIT_SEND_HOME` da `test=Pass; instanceTest=False; ownTest=True; own=True`. Ana, Bruno y Carla suben al coche con `LeaveForHome` y llegan a su solar de casa (sim 3637–3639). FAIL **falso**: el reclutador del mod (`BusinessSession.Recruit`, clientes que vuelven según sus estrellas) los trajo de vuelta ~36 min después, y el banco no reiniciaba el reloj de `SERVICE_LINGER` al salir del solar. |
| `20261203_140356` | **PASS.** Jugador y acompañante comen y pagan (2 platos); Ana, Dario y Bruno comen y pagan; Carla se va de la cola por la espera original (45 sondeos) sin que la adelanten; Carla y Dario salen del solar (`SERVICE_LEFT_LOT`); ningún NPC liberado se queda. |

**Confirmado en el juego:** el test de la *definición* nativa de `GoHome` pasa, pero el test de la *instancia* (el que llama la cola) falla. En el código decompilado de TS3 los dos son el mismo test, así que lo cambia algo instalado en el juego del usuario (mods que parchean TS3 en tiempo de ejecución). `LeaveForHome` pasa su test, entra en la cola y el Sim se va en coche como con el `GoHome` nativo.

Cambio en el banco (solo laboratorio):
- `SERVICE_LINGER` reinicia su reloj cuando el NPC sale del solar (`SERVICE_LEFT_LOT`);
- no cuenta a quien está en otro grupo activo, como un cliente que vuelve con el reclutador.

En `20261203_140356` la recogida de la mesa falló una vez por grupo (`FAIL Clean` en los grupos 1 y 5). En el grupo 1 se reintentó con éxito; el del grupo 5 fue al final del escenario.

En el vídeo (`20261203_134802`): podio con clientes en cola y el anfitrión detrás; el grupo del jugador come sentado con cubiertos y plato. No hay poses en T ni transiciones rotas. La salida de los clientes no sale en cámara (el director solo sigue a grupos activos); la confirma el registro.

## Paquete
- Base: 0.36.21 exacta (`90c57723…`).
- Solo cambia la DLL (0.36.22.0). Fuentes cambiadas: `Bootstrap.cs` y `BusinessSession.cs`.
- Un único `.package`, sin DLL en Overrides.
- Gate: `compile.py` + 59 suites PASS.
- SHA-256: `49ee10fec443a051aaeb7770aa0a4cf570ca87e896458bb918119bfbf501a3c6`.
- Instalada con TS3 cerrado. Respaldo: 0.36.21.

## Límites
- Un cliente que vuelve poco después de irse es el reclutador del mod (clientes que repiten según sus estrellas), no un fallo de salida. TS2 no tiene una espera explícita antes de volver; si se quisiera, sería una adaptación nueva.
- Si también se rechaza `LeaveForHome`, el registro lo dirá (`own=False`), con los tests de cada paso.
- No hay recuperación si un plato reservado se pierde de otro modo (en TS2 no puede pasar).
