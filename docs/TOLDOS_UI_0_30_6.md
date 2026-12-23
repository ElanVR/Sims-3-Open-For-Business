# Toldos 0.30.6: Atrás y reapertura

El usuario confirmó la mejora visual de 0.30.5, pero Atrás no respondía y la
reapertura terminó en un cierre del juego. Se retiraron los botones privados de
Deshacer/Rehacer a petición del usuario; los controles globales y Ctrl+Z/Y siguen.

## Investigación y corrección

- El layout original Build coloca Atrás (115904816) en el mismo padre que los
  catálogos: área `(7,5,42,144)`. La raíz de toldos ocupa `(0,0,533,159)` y se
  elevaba después del botón, por lo que interceptaba su ratón. Ahora Atrás se
  eleva después de finalizar la apertura; los fondos no pueden adelantarse.
  Se conserva su callback nativo y el relevo de navegación 0.30.5.
- Se sigue `BuildController.Unload`: ocultar, soltar las referencias y callbacks,
  después `Layout.Shutdown` y `Layout.Dispose`, sin `RemoveChild` previo ni
  `Window.Dispose` adicional. `UIWindowShutdownCallback` solo retira el registro
  de eventos: un handle no nulo en un wrapper ordinario no acredita que su
  ventana C++ siga viva. La ruta anterior podía intentar destruirla otra vez.
- Cerrar o desmontar invalida las aperturas encoladas. Se impiden aperturas
  reentrantes durante creación/cierre y peticiones ligadas a otro controlador
  o generación de mundo.
- Se conservan capas/radios, entrada, historia global, modelos, orientación,
  topología, marcadores y todos los textos/localización numérica.

## Informe nativo guardado

`xcpt ... 26-10-30 08.58.46` y `TS3W.exe.13232.dmp` están copiados en la etapa.
La excepción es BREAKPOINT `0x80000003`, dirección `0x0058DBF6`, con la VM en
`0x00E54BFB`/`0x00E5A77E`. Este stack no identifica el método C# preciso: no
permite afirmar por sí solo que la doble destrucción fuera la única causa.
Los dos ScriptError previos son correcciones de ErrorTrap, sin excepción de
Awning. El OFBDebug anterior pertenece a otra sesión y no contiene estos eventos.

## Verificación

`tools/verify_awning_ui_0306.py` ejecuta XML y C# de producción:

- Clic por coordenadas en el área original de Atrás; el test anterior llamaba
  directamente a Button.Press y eludía la superposición.
- Cuarenta aperturas/cierres con destrucción del layout que no pone a cero el
  wrapper ordinario; detecta la destrucción adicional y el detach prematuro.
- Cancelación de aperturas pendientes, ausencia de botones privados y regresión
  de capas, radios, categorías, modos y fallos de limpieza.
- Cuatro controles negativos con fuentes/layouts exactos 0.30.5 que reproducen
  los fallos de Atrás, ownership, cola y controles retirados.
- Entrada, captura, colocación e historia global; compilación con DLL reales y
  las 59 suites generales. El paquete solo cambia S3SA y el catálogo LAYO.

Son pruebas locales con fronteras explícitas; no ejecutan el administrador UI
C++ ni certifican ausencia de cierres nativos. El usuario prefiere validar TS3
personalmente: probar Atrás, otra categoría, reaperturas y salida a Comprar/Vivir.

Etapa: `D:/TS3_Modding_Build/OFB/awning_ui_0_30_6`. Conserva paquete y fuentes
0.30.5, diagnóstico y backup de instalación. No se modifican partidas ni STBL.
