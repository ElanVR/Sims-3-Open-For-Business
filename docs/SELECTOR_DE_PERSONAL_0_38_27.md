# Abren Negocios 0.38.27 — Un único selector para asignar personal

Pedido (10/12/2026): «Necesito que estandarices la forma de asignar tareas a los empleados… Al seleccionar la
interacción de "Asignar recepcionista" por ejemplo, debe aparecer un UI bien diseñado en donde me deje escoger de
entre el personal del negocio en donde está ubicado el objeto… Este UI debe mostrar la foto del empleado, su
asignación actual y sus insignias. Esta interacción debe estar disponible siempre».
Decisión sobre la mesa de trabajo y la limonada: «Puesto fijo como en la caja».

## Qué cambia

Todas las asignaciones abren ahora el mismo selector (el ObjectPicker nativo de TS3, con la fuente nativa).
Tiene tres columnas:

| Columna | Contenido |
|---|---|
| Nombre | Foto y nombre del empleado |
| Asignación actual | Su tarea (Ventas, Caja, Cocina…), «Descanso», «Sin asignar» o «Asignado aquí» si ya ocupa este objeto |
| Insignias | Sus insignias de talento con su nivel, o «Sin insignias» |

La lista incluye a todo el personal del negocio del solar del objeto, **esté o no en el solar**.

| Objeto | Entrada | Antes | Ahora |
|---|---|---|---|
| Atril del restaurante | Asignar anfitrión / camarero / chef | Selector con foto, sin insignias | Selector común |
| Caja registradora | Asignar | Selector con foto, sin insignias | Selector común |
| Sillón de peluquería | Asignar estilista | Selector sin fotos | Selector común; se mantiene la fila «Cualquier estilista disponible» |
| Camilla de masajes | Asignar masajista... | Un submenú con los empleados **presentes** | Una entrada que abre el selector; la familia propietaria puede elegirse a sí misma; fila «Quitar asignación» |
| Puesto de limonada | Asignar a vender limonada... | Un submenú con los empleados **presentes** (orden puntual) | Una entrada, el selector y un **puesto fijo**; fila «Quitar asignación» |
| Mesa de trabajo | Asignar tarea a... | Un submenú empleado × producto, solo con empleados **presentes** y la mesa libre | Una entrada, el selector, luego el producto (si hay más de uno) y el diseño; **puesto fijo**; fila «Quitar asignación» |

## Puesto fijo (limonada y mesa de trabajo)

- **Limonada.** El empleado elegido queda asignado al puesto. Cada vez que esté en el solar y de turno
  (negocio abierto o personal convocado), va solo al puesto y lo atiende hasta que acaba su turno, como el cajero
  asignado a una caja. «Quitar asignación» libera el puesto.
- **Mesa de trabajo.** Si el empleado está en el solar y la mesa está libre, se mantiene la conversación
  original de encargo, en la que el empleado acepta. En los demás casos (ausente u ocupado), el puesto se guarda
  directamente: el empleado pasa a Fabricación y, en cada turno, fabrica en esa mesa el producto y el diseño
  elegidos.

## Textos nuevos (23 idiomas)

«Asignación actual», «Insignias», «Asignado aquí», «Quitar asignación».

## Validación

| Prueba | Resultado |
|---|---|
| Compilación | OK |
| Batería de 59 suites | PASS |
| Flujo del probador | PASS, 1452 comprobaciones |
| Contratos de masaje/limonada | PASS |
| Contratos de catálogo de textos | PASS |

Banco en juego, escenario `massage_business` ampliado con los selectores:

| Ejecución | Resultado |
|---|---|
| 20261210_083323 | PASS, pero las fotos no salían: la fila «Quitar asignación» iba primero y el selector toma el formato de columna de la primera fila. Corregido: esa fila va al final, con el mismo tipo de celda. Esta primera compilación quedó apartada en `Abren_Negocios_TS3_0.38.27_primera_sin_fotos`. |
| 20261210_090056 | Todos los pasos del selector correctos. El escenario falló porque el masaje de prueba lo compró otra Sim del solar en vez de la clienta de prueba; es azar del escenario, ajeno al selector. |
| 20261210_091044 | PASS completo |

Comprobado en el juego:

- la camilla ofrece una sola entrada; el selector muestra foto, asignación e insignias, y la fila propia de la familia propietaria;
- la limonada guarda el puesto fijo de Diego y él va a atenderlo; aparece «Asignado aquí»; «Quitar asignación» lo libera;
- «Quitar asignación» vacía la camilla;
- la mesa de trabajo abre el mismo selector.

Fotogramas revisados en `outputs/selector_0_38_27/fotos_*.png`.

Sin banco en juego (cubiertos por compilación y batería): la caja, el atril del restaurante y el sillón de peluquería
(mismo selector), la elección de producto y diseño de la mesa, y la llegada de un empleado ausente a su puesto fijo.

Paquete instalado: SHA-256 `cafcff2317188fe985bf2002802947ffbb7cdf103ffa305ae6c547d729a8ed7a`.

## Instalación

Instala únicamente con TS3 cerrado. Es un solo `.package` completo que reemplaza a 0.38.26; no hay DLL en
Overrides. Las partidas guardadas no se modifican.
