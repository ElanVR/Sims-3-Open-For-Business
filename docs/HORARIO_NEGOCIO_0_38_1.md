# Abren Negocios TS3 0.38.1 — Horario del negocio con aspecto nativo

## Qué cambia

El panel **Negocio… › Horario del negocio** funciona igual que en la 0.38.0, pero ahora se construye con las piezas de los menús del propio juego. Antes se estudiaron los diálogos nativos de TS3 («Establecer turnos», «Horario de clases», «Previsión del tiempo», «Gestión de personal»…): se renderizaron con su arte y sus fuentes y se catalogaron sus botones e iconos.

Lenguaje de diseño nativo que ahora sigue el panel:

| Elemento | 0.38.0 | 0.38.1 (nativo) |
|---|---|---|
| Fondo | panel genérico rectangular | **marco modal nativo** (`DialogDrawable` dc8f5eac…, el de «Establecer turnos» y «Aceptar/Cancelar»), con la burbuja abajo a la derecha que aloja la X y la marca |
| Título | texto suelto con una raya debajo | Trebuchet EA negrita 11 pt, azul `#004479`, sobre el brillo de título de los diálogos |
| Tabla | franjas de color hechas a mano | panel redondeado con cabecera, lista clara y líneas de columna, como en «Horario de clases» |
| Día laborable / libre | botón grande con el nombre y un piloto verde o gris hecho a mano | **casilla nativa** del juego con el nombre al lado; el nombre se atenúa en los días libres |
| Cambiar la hora | botones cuadrados «−»/«+» | **botones redondos − / +** del juego (los de Crear un Sim) alrededor de la hora, en un campo hundido |
| Copiar a toda la semana | botón ancho «Copiar lunes a toda la semana» | **botón pequeño de copiar en cada fila** (el de «Copiar capa» de Crear un Sim). Copia el horario de ese día a los demás días laborables; los días libres no cambian. Al pasar el ratón dice «Copiar martes a toda la semana» |
| Aceptar / Cancelar | dos botones con texto | **botón redondo de cristal con la marca** y **botón pequeño con la X**, abajo a la derecha, como en todos los diálogos nativos; al pasar el ratón dicen «Aceptar» y «Cancelar» |

Al hacer clic en el nombre del día o en el texto «Abrir y cerrar automáticamente…» también se cambia la casilla, igual que en las opciones del juego.

Las cuatro imágenes caseras de la 0.38.0 (pilotos y casilla) ya no se usan y se han quitado del paquete. Los textos (23 idiomas) no cambian.

## Archivos

- Maqueta: `tools/build_business_schedule_ui_0381.py`. Copia la estructura de los controles nativos de los layouts del juego (`SetHoursDialog`, `AcceptCancelDialog`, `CASCompositor`, `CAPCCMAdvanced`); todas las imágenes son referencias al arte instalado y no se copia ningún arte.
- Panel: `ui/business_schedule/scripts/BusinessScheduleDialog.cs`. Cada casilla es una pareja marcada/desmarcada que se alterna, hay zonas de clic en los nombres y un botón de copiar por fila (oculto en los días libres), los botones redondos tienen descripción emergente y el nombre se atenúa en los días libres.
- Versión: `modules/core/lifecycle/Bootstrap.cs` (0.38.1).
- Paquete: `tools/package_business_schedule_0381.py`, sobre la 0.38.0 exacta. Sustituye la DLL y la maqueta y retira las 4 imágenes; los demás recursos quedan idénticos byte a byte.
- Instalación: `tools/install_business_schedule_0381.py`, solo con TS3 cerrado. La 0.38.0 se conserva para volver atrás.
- Estudio del diseño nativo: `D:/TS3_Modding_Build/OFB/native_ui_study` (layouts, estilos de texto).

## Validación

- 59 suites de regresión: PASS.
- Banco de pruebas en el juego, escenario `schedule`: PASS (ejecución final `D:/TS3_Modding_Diagnostics/test_bench/20261206_121422`; captura en `docs/horario_negocio_0_38_1.png`). Vídeo revisado fotograma a fotograma:
  - las casillas, los botones redondos y los botones aceptar/cancelar se ven con el arte nativo;
  - se pulsaron de verdad la casilla automática, la casilla de un día (pasa a «Día libre»), el nombre del día (vuelve a laborable), «+» (9:00 → 9:30, 8½ h) y «−», el botón de copiar de una fila (copia su horario a los demás días laborables y respeta los días libres), y después «Aceptar»;
  - se guarda exactamente lo esperado, y el negocio abre y cierra solo con el personal avisado antes.
- Comprobado en el juego: un diálogo sin `DialogDrawable` sale sin marco. Por eso se usa el marco modal nativo y no el panel genérico.
- Defectos visuales encontrados en los vídeos y corregidos:
  - la línea entre «Abre» y «Cierra» cortaba el texto «Día libre»: ahora va por tramos y se oculta en los días libres;
  - al copiar las banderas de la ventana nativa sin el resto de propiedades del diálogo, aparecía en la esquina superior derecha la casilla de cierre por defecto del motor, sin estilo. Ahora se copian todas (`DialogFlags=0`, `CloseButtonDrawable`…) y ya no sale.
- Pendiente: tu validación en el juego.
