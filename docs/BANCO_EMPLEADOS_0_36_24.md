# Banco de empleados contratados 0.36.24: camareros, chefs, anfitriones, estilistas y personal de tienda

Continúa `BANCO_NEGOCIOS_0_36_23.md`. Esta ronda prueba los negocios desde el punto de vista de los **empleados contratados**: anfitrión, chef, camarero, estilista, cajero, vendedor y reponedor. Además corrige la cantidad de camareros de los restaurantes sin dueño y la forma en que el banco monta los escenarios.

## Cuántos camareros pone TS2 en un restaurante sin dueño

Fuente: el `objects.package` de TS2 Legacy, EP3, grupo «Dining - Podium» `7F38AAD5`.

- `2000` «Function - Main - Podium»: si no hay anfitrión, crea uno. Si no hay camarero y el solar no tiene dueño, llama a `2061`.
- `2061` «Calc - Podium - Num Servers (w/ obj)»:
  - `Local0` = tamaño del array 1 del podio, es decir, todas las mesas de comedor e islas que encuentra `2009` «Find Valid Tables».
  - Si no hay mesas, devuelve 0. Si las hay, devuelve `min(Local0 / 7, 3)`. Las constantes salen de BCON `0x1001` «Tuning - General» = `[7, 3]`.
  - `2000` suma 1 al resultado.
- En un solar con dueño, `2061` devuelve 3. Ese valor solo lo usa la prueba «Assign Job Server».

**Regla:** camareros = `1 + min(floor(mesas / 7), 3)`.

- Esto da 1 camarero hasta 6 mesas, 2 con 7 a 13 mesas, 3 con 14 a 20 y 4 a partir de 21.
- Anfitrión: siempre 1.
- Chef: uno por fogón del restaurante (sin cambios).

**En el mod:**
- `ClothingCommunity.CommunityWaiters(int tables)` aplica la regla.
- `RequiredStaff(StaffJob.Waiter)` cuenta las mesas con `RestaurantNative.FindTables(lot, true)`.
- Suite `CommunityRestaurantTests`: 0, 6, 7, 13, 14, 21 y 40 mesas, y la plantilla completa con 14 mesas (3 camareros, 1 anfitrión) y con 21 (4 camareros). Resultado: 55 comprobaciones.

## Montaje de los escenarios (lo que vio el usuario: cocinas pegadas al podio)

**Causa:**
- El banco reutiliza un solar del jugador. La cocina base de los escenarios de cocina (sillas, mesa, encimera, bandeja, fogón) seguía en pie cuando se montaban encima los escenarios de negocios.
- Además, el restaurante contratado se colocaba con una orientación no cardinal.

**Corrección (solo en el banco, `automation/TestBench.cs`):**
- `RetireKitchen`: antes de montar el restaurante contratado, la tienda en el solar del hogar o la mesa de trabajo, retira los 7 objetos de la cocina base (soltando primero lo que se lleve en la mano). Traza: `FIXTURE_KITCHEN_RETIRED`.
- Los escenarios de cocina se ejecutan primero (`BENCH_ORDER`).
- `Cardinal(ref Fw, ref Rt)`: el restaurante contratado se alinea a los ejes del solar. Los fogones van a ±2 m (antes ±1,4).
- `Reach`: antes de admitir clientes, planifica una ruta desde la entrada del solar a cada ranura de ruta de cada objeto (si no hay ranuras, a un radio de 0,6–1,8 m). Si no se llega, el escenario falla con `unreachable objects`. Traza: `FIXTURE_REACH`.
  - Comprobación estricta, todas las ranuras: podio, fogón, mostrador, probador, máquina de entradas y sillones de peluquería.
  - Comprobación normal: mesas, sillas, fregadero, cartel y estanterías.

## Peluquería: los clientes se repartían mal

**Hallazgo:** con dos estilistas contratados, todos los clientes hacían cola en el sillón 1 y el segundo estilista no hacía nada.

**Corrección del mod:** `SalonService.Request` elige, entre los sillones libres con estilista, el que tiene menos clientes esperando (`WaitingFor`). TS2 manda al cliente a un sillón libre con estilista.

**Banco 12 `hired_salon`: PASS.**
- Los dos estilistas atendieron.
- Diego ganó experiencia de cosmetología (0 → 60).
- Ingresos: §232.

**Banco 13 `hired_salon`: PASS.**
- Diego hizo 3 cambios de imagen y Paula 1. Paula pasó de 0 a 30 de cosmetología.
- Sueldos §210, todos pagados.

## Restaurante con anfitrión, chef y camarero contratados

**Banco 13:**
- El anfitrión recibió 2 grupos, el chef cocinó 2 y el camarero sirvió 2.
- Sueldos §840, todos pagados.

El veredicto salió en falso por dos defectos del banco:
1. Ana pidió ayuda con el menú (`AskForHelp`, un 15 % de los clientes en TS2). En un restaurante sin vendedor nadie la atiende, así que a los 45 minutos rechaza el menú y se va. Esto es TS2. El banco lo contaba como «visita perdida»; ahora lo registra como `declined_menu` (`SERVICE_DECLINED_MENU`).
2. Ana y Carla se fueron a casa (`atHome=True`) y volvieron después como clientes nuevos. El banco las marcaba como «se quedaron en el solar». Ahora no cuenta a quien tiene una visita nueva (`SERVICE_RETURNED`).

**Banco 14:**
- Los cuatro comensales rechazaron el menú al precio por defecto. Uno pidió ayuda sin atender; los otros tres empezaron con interés 36–40 y subieron 3–4 puntos por ciclo, sin llegar a 99 en los 15 ciclos.
- Esa es la tabla de TS2 (`7F4A60B2:1006`, `OriginalCustomerTuning`): sin vendedor, aceptar depende del azar inicial, del hambre y de la fidelidad.
- El banco contaba esos grupos como «alimentados».

**Corrección del banco:**
- Los grupos que rechazan el menú se cuentan aparte (`declinedParties`).
- Mientras ningún grupo NPC haya comido y los tres empleados no hayan servido, un cliente que rechazó y se fue vuelve como llegada nueva, como vuelven los vecinos en TS2 (`SERVICE_READMIT`, máximo 3).

## Tienda con cajero, vendedor y reponedor contratados

**Banco 14 `employees`:**
- Cajera: 5 cobros, 7 turnos de caja, +367 de experiencia de caja.
- Vendedor: 21 conversaciones de venta, +364 de experiencia de ventas.
- Reponedor: 7 reposiciones, 5 de 5 artículos agotados repuestos.
- Sueldos §988, de los que se pagaron §828 (el resto queda como sueldo pendiente).
- Compraron 5 de 7 NPC.

Única falta:
- Tras unas 12 horas de turno, los tres empleados salieron a descansar a la vez. El solar no tiene comida ni cama, así que no recuperaron sus necesidades en 60 minutos y se fueron a casa (`EMPLOYEE_BREAK_HOME`, regla de TS2).
- Elena esperaba en la caja sin cajero y se rindió. En TS2 ese cliente deja el artículo y se va.
- El banco ahora lo registra como `left_no_cashier` (no es un fallo de cobro) cuando no hay ningún cajero contratado de servicio en el solar.

## Otros ajustes del banco
- Personal reutilizado entre escenarios: `Rested()` al llegar. Sin eso, la regla de descanso de TS2 los mandaba a casa agotados.
- Convocatoria de personal: si al minuto no están de servicio y el dueño no tiene «Convocar empleados» en cola, se repite (`EMP_CALL_RETRY`). La primera orden la descarta TS3 antes de ejecutarse: no aparece ningún `BUSINESS_SIGN` hasta la repetición, y ahí `called=3; onDuty=True`.
- Niño que se va con su padre o madre (`FollowParent`): estado `left_with_parent`, que no es un fallo.

## Diagnóstico añadido al mod (sin cambio de comportamiento)
- `Bootstrap.Notify` registra cada aviso (`NOTIFY`).
- `EmployeeOrder` registra las órdenes al personal: `EMPLOYEE_ORDER_QUEUE`, `EMPLOYEE_ORDER_SCENE` y `EMPLOYEE_ORDER_APPLIED`, con `EmployeeManagement.BusyText`.
- `BusinessSign` registra un fallo de ruta y el resultado de «Convocar empleados» (`BUSINESS_SIGN`).

## Resultado final
- **`hired_restaurant` (banco 15): PASS.**
  - Carla comió y pagó, atendida por los tres empleados contratados. El veredicto exige anfitrión, chef y camarero con al menos un grupo cada uno, sueldos pagados e ingresos.
  - Ana, Bruno y Dario rechazaron el menú, como en TS2.
- **`employees` (banco 16): PASS.**
  - Cajera: 2 cobros (+328 de experiencia de caja). Vendedor: 47 conversaciones de venta (+621). Reponedor: 9 reposiciones, 6 de 6 artículos agotados repuestos.
  - Sueldos §1154, todos pagados. Ingresos §615.
  - Unas 10 horas después de abrir, los tres empleados se fueron a casa por descanso. Elena se rindió en la caja (`left_no_cashier`). Durante la luna llena de TS3, dos empleados se convirtieron en zombis y siguieron trabajando.
- **`hired_salon` (bancos 12 y 13): PASS.**
- El banco 15 se interrumpió durante `employees`: el disco D: se desconectó y el ejecutor no pudo restaurar producción. Al volver D:, `recover()` devolvió 0.36.23 (hash verificado) y el banco 16 repitió el escenario.

## Release 0.36.24 (instalada)
- Paquete: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.24/Elanvr_OpenForBusiness_TS3.package`, SHA `e83d16a1cb1e4a0c5bc3f219d7fdb95669580ec970bdb10dfef77994ac102ff3`.
  - 8175 recursos: solo cambia la DLL y todo lo demás es idéntico byte a byte a 0.36.23.
  - No hay DLL en Overrides.
- Respaldo: 0.36.23. Instalada con TS3 cerrado; partidas sin tocar.
- Gate: compilación + 59 suites PASS.
- 6 fuentes cambiadas: `ClothingCommunity`, `Interactions`, `Bootstrap`, `SalonService`, `EmployeeManagement` y `EmployeeOrder`. Los hardlinks están intactos.
- Scripts: `tools/package_business_bench_03624.py` y `tools/install_business_bench_03624.py`.

## Validación nativa pendiente (jugando)
- Diálogo de contratación y de sueldo.
- Crear un Sim en ropa y peluquería.
- Selector de mascotas del jugador.
- Nombre y descripción en las mesas de trabajo.
- Un recorrido completo en una partida normal, con un restaurante comunitario de 7 o más mesas para ver el segundo camarero.
