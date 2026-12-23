# Abren Negocios TS3 0.38.2 — Gerentes como en TS2

## Qué se revisó

Se comparó la lógica del gerente del mod con la de TS2 (controlador de gestión de empleados, *Manager Behavior*, social «Asignar tarea» y las tablas de prioridad BCON). Cada diferencia se te consultó; esta versión aplica lo que decidiste.

| Tema | Antes (0.38.1) | Ahora (0.38.2, como TS2) |
|---|---|---|
| Fabricar (juguetes, flores, robots) | urgencia fija 1 si había una mesa de trabajo | la urgencia depende de las piezas terminadas que haya: ≤ 2 → urgencia 3, menos que las agotadas → 2, ≤ 10 → 1, más → 0. Prioridades de TS2 tal cual: urgencia 1 → 1, 2 → 430, 3 → 330 (en TS2 la urgencia 2 pesa más que la 3). Cuenta lo que hay en el solar, en el inventario del dueño y en el de la familia |
| Fabricante con una tarea más urgente | no se le podía mover mientras fabricaba | termina la pieza que tiene entre manos y después cambia de tarea; la mesa no corta la pieza |
| Vender limonada | el gerente no la tenía en cuenta | nueva tarea «Vender limonada» del gerente: prioridad 280/350/440 según el hambre media de los Sims del solar (> 75 / ≤ 75 / ≤ 50), si hay un puesto utilizable |
| Cómo da las órdenes | cambio silencioso | el gerente va hasta el empleado y hace el social «Asignar tarea» (animación OrderAccept); el cambio se aplica al terminar. Si el social no llega a hacerse en 20 minutos del juego, el cambio se aplica igualmente (salvo que el dueño haya dado otra orden mientras) |
| Cajero | un cajero normal nunca recibía otra tarea | sin esa regla: se le puede mover como a cualquiera (TS2 no la tiene) |
| Varios gerentes | solo actuaba uno | todos actúan y se reparten la misma lista de tareas |
| Ritmo | varias órdenes por pasada | una orden por gerente cada 30 minutos, para la tarea más urgente sin cubrir |
| Llamar para informarse | se ofrecía siempre | solo si nadie de la familia del dueño está en ese solar |

Notas de interpretación:
- En TS2 la limonada cuenta los puestos con el gráfico 2; aquí se interpreta como «puesto utilizable» (no destrozado).
- Cada gerente toma la primera tarea sin cubrir para la que tiene a alguien adecuado (TS2 solo mira la primera; con los filtros propios de TS3 eso podía bloquear al gerente).
- Un vendedor atendiendo o un fabricante con una pieza a medias reciben el cambio sin el social, para no interrumpirles.
- El empleado que vende limonada conserva su tarea en la lista de personal; solo se le manda al puesto.

## Fallos buscados

No se encontró ningún fallo grave independiente de estas diferencias. La deriva de la tarea de fabricar (urgencia fija) queda corregida con el cambio de fabricar.

## Archivos

- `modules/shared/employees/BusinessManagers.cs`: lógica del gerente (necesidades, una orden por gerente, órdenes pendientes con plazo, limonada, fabricar).
- `modules/core/business/BusinessModel.cs`: reglas `ManagerRules` (urgencias de fabricar y limonada, prioridades, plazo de 20 minutos).
- `modules/shared/employees/EmployeeOrder.cs`: `ManagerOrders` (cola del social del gerente) y la orden de limonada.
- `modules/services/massage_lemonade/LemonadeService.cs`: `ManagerLemonade` (puestos, hambre media, mandar al puesto).
- `modules/services/crafting/WorkbenchInteraction.cs`: la mesa termina la pieza y se detiene si al fabricante le cambian la tarea.
- `ui/business_hud/scripts/BusinessUI.cs`: «Llamar para informarse» solo a distancia.
- Versión: `modules/core/lifecycle/Bootstrap.cs` (0.38.2).
- Paquete: `tools/package_managers_0382.py`, sobre la 0.38.1 exacta; solo cambia la DLL.
- Instalación: `tools/install_managers_0382.py`, solo con TS3 cerrado. La 0.38.1 se conserva para volver atrás.

## Validación

- Pruebas propias de la 0.38.2 (`tools/verify_manager_parity_0382.py`): 43 comprobaciones PASS y 13 controles negativos rechazados (cada regla de TS2 es imprescindible: si se quita, la prueba falla).
- Verificadores anteriores de gerentes: `verify_managers_0290` PASS (11 controles) y `verify_manager_call_0290` PASS (4 controles). `verify_manager_restock_0293` y `verify_manager_regression_0294` fallan solo en `CashierRetainsDuty`, que comprobaba la regla del cajero fijo que decidiste quitar.
- 59 suites de regresión: PASS.
- Banco de pruebas en el juego, escenario nuevo `manager`: PASS (`D:/TS3_Modding_Diagnostics/test_bench/20261206_140614`). Tienda en el solar del dueño con una mesa de juguetes sin existencias y un puesto de limonada. Paula es la gerente con «encargarse del negocio» (el dueño está presente). Lucia y Diego se quedan sin tarea:
  - 1.ª pasada: una sola orden. Paula va hasta Diego (a 0,64 m) y hace el social «Fabricar para el negocio» (Diego lo recibe como `BusinessSocialReceiver`). Al terminar, Diego pasa a fabricar y empieza en la mesa (`WorkbenchInteraction`). Fabricar: urgencia 3, prioridad 330.
  - 2.ª pasada, 30 minutos después: fabricar ya está cubierto, así que la siguiente orden es «Vender limonada» a Lucia (urgencia 2 por el hambre media, prioridad 350). Lucia recibe el social y se pone al puesto (`LemonadeOperate`).
  - Nunca hubo más de una orden por pasada.
- Vídeo revisado cuadro a cuadro (ejecución `D:/TS3_Modding_Diagnostics/test_bench/20261206_143612`, PASS; repetida en `20261206_202322`, PASS):
  - Paula va hasta Diego y hace la animación OrderAccept; Diego va a la mesa y fabrica (cajón, pieza de ladrillo, cobro de 32 §);
  - 30 minutos después, Paula hace el mismo social con Lucia, que va al puesto y se sienta;
  - en la ejecución con lluvia Diego llega a la mesa con el paraguas y lo guarda él solo antes de fabricar (comportamiento nativo).
- Hallazgos del banco que no son de esta versión:
  - en una ejecución (`20261206_142150`) la gerente renunció a mitad de prueba por la revisión horaria de condiciones de TS2 (azar por ánimo, afinidad con el dueño y sueldo). Es el comportamiento previsto; el banco ahora paga bien al personal para que no interfiera;
  - en esa misma ejecución el social de la primera orden no llegó a empezar (código de socials compartido con las órdenes del dueño) y se aplicó la orden de respaldo: el cambio de tarea se hizo igual;
  - el puesto de limonada tarda en aparecer en pantalla cuando la cámara llega a él (lo confirmaste viéndolo en directo). Coincide con el disco C: casi lleno (menos de 300 MB libres), que además impidió arrancar una prueba (TS3 avisa de «poco espacio en el disco duro»). Los recursos del puesto son idénticos a los de la 0.37.1, salvo las categorías del catálogo de la 0.37.4.
- Pendiente: tu validación en el juego, sobre todo la animación de la orden, la venta de limonada y que el fabricante termine la pieza antes de cambiar de tarea.
