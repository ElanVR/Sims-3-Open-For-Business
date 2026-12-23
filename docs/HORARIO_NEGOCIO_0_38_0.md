# Abren Negocios TS3 0.38.0 — Horario del negocio

## Qué hay de nuevo

En el menú **Negocio…** (teléfono, ordenador o el propio Sim, tanto en el solar como desde el smartphone) aparece una opción nueva: **Horario del negocio**. Abre un panel con el estilo nativo de TS3 (el mismo de «Información del negocio»):

- **Una fila por día**, de lunes a domingo. Los nombres de los días y las horas los pone el propio juego, así que salen en tu idioma y respetan el reloj de 12 o 24 horas.
- **Días libres**: pulsa el nombre de un día para cambiarlo entre laborable y libre. Un día libre sale con el indicador gris, la fila apagada y el texto «Día libre». Ese día el negocio no abre solo y no se llama al personal.
- **Abre / Cierra**: los botones «−» y «+» mueven la hora de 30 en 30 minutos. Al pasar el ratón por encima se ve qué hace cada botón.
  - Si el cierre es anterior a la apertura, el turno termina al día siguiente (por ejemplo, de 20:00 a 02:00). Lo indica la descripción emergente de la hora de cierre.
  - Si la apertura y el cierre son la misma hora, ese día abre 24 horas.
- La columna **Horas** muestra la duración de cada día. Debajo aparece el resumen semanal: días abiertos y horas por semana.
- **Copiar «día» a toda la semana** copia el horario del último día que tocaste a todos los días laborables. Los días libres se quedan como están.
- **Abrir y cerrar automáticamente según este horario** activa o desactiva el horario. La primera vez que abres el panel viene marcado. Si lo desmarcas, el horario se guarda pero no se aplica.
- **Aceptar** guarda el horario y muestra una notificación. **Cancelar** no cambia nada.

## Cómo funciona en el juego

Con la apertura automática activada:

1. **30 minutos antes de abrir** se llama a los empleados. Vienen al solar y, mientras el negocio sigue cerrado, reponen o limpian como ya hacían (se les paga mientras están en el trabajo, como en TS2).
2. **A la hora de apertura** el negocio abre solo y el cartel cambia a «Abierto».
3. **A la hora de cierre** cierra solo. Los empleados se quedan hasta atender a los clientes que estén pagando o comiendo y después se van a casa.

Reglas que se respetan:

- Igual que antes, el negocio solo abre si hay alguien del hogar propietario en el solar o un gerente asignado. Si no hay nadie al empezar el turno, abre en cuanto llega el dueño o un gerente dentro del horario.
- Si cierras a mano en mitad del turno, no se vuelve a abrir solo hasta el siguiente turno.
- Si abres a mano fuera de horario, no se cierra solo.
- El submenú antiguo **Horario → Hora de apertura / Hora de cierre** sigue funcionando: ahora cambia la hora de todos los días laborables.

Partidas anteriores: hasta que abras el panel por primera vez, el negocio usa las horas que ya tenía (por defecto de 9:00 a 18:00) para todos los días. La partida no cambia hasta que aceptes el panel.

## Adaptación

TS2 «Abren Negocios» no tiene un horario semanal: solo existe el cartel de abierto/cerrado manual. Esta función es nueva y la pediste tú. Todos los textos nuevos están traducidos a los 23 idiomas de TS3 mediante una tabla STBL privada, así que no se añadió ningún literal al catálogo.

## Archivos

- Lógica: `modules/core/business/BusinessModel.cs` (`BusinessDayHours`, `BusinessScheduleRules`) y `modules/core/business/Market.cs` (`Tick`).
- Interacción: `modules/core/interactions/Interactions.cs` (BusinessPhone, comando 5) y `modules/core/lifecycle/Bootstrap.cs`.
- Panel:
  - `ui/business_schedule/scripts/BusinessScheduleDialog.cs`;
  - maqueta, iconos y textos generados por `tools/build_business_schedule_ui_0380.py`.
- Paquete: `tools/package_business_schedule_0380.py`, que parte del 0.37.4 exacto. Sustituye la DLL y añade 28 recursos: 1 maqueta, 4 imágenes y 23 STBL. Todos los demás recursos quedan idénticos byte a byte.
- Instalación: `tools/install_business_schedule_0380.py`, solo con TS3 cerrado.

## Validación

- 59 suites de regresión: PASS.
- `ManagerRuntimeTests` (`Market.Tick` real extraído): 139 aserciones; 19 son nuevas del horario. Cubren el aviso previo, la apertura y el cierre por sí solos, el cierre manual respetado, la apertura manual fuera de horario, el día libre, la espera sin supervisor, el turno nocturno, las 24 horas y la rejilla de 30 minutos.
- Banco de pruebas en el juego, escenario `schedule`: **PASS** (ejecución `D:/TS3_Modding_Diagnostics/test_bench/20261206_093058`, vídeo revisado fotograma a fotograma):
  - el menú muestra «Negocio… / Horario del negocio» (en el móvil) y la prueba de la interacción pasa;
  - el panel muestra los días libres, el turno nocturno (20:00–2:00, 6 h) y el resumen semanal;
  - se pulsaron de verdad la casilla, un día (pasa a «Día libre» y vuelve) y los botones «+» y «−»; «Aceptar» guarda exactamente lo esperado;
  - los empleados recibieron el aviso 28 minutos antes y ya estaban en el solar 15 minutos antes de abrir;
  - el negocio abrió solo (cartel verde) y cerró solo al terminar el turno (cartel rojo); el personal cobró y se fue;
  - 40 minutos de juego después seguía cerrado.
- Paquete instalado: `e3ca110fb3487d811744e57740bd1e2a5fe19e30d183381f102eb923a0a647e9`. La versión 0.37.4 se conserva como copia para volver atrás.
- Pendiente: tu validación en el juego.
