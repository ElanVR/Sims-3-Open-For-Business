# Restaurante como cliente: reconstrucción del flujo — 0.36.2

La sesión `OFBDebug_Export_122BA065.xml` muestra a la visita44 (Sim29207) bloqueada en WaitingOrder tras VISITOR_WAITER_READY: no aparece selección ni envío. Hay cinco saludos fallidos antes del éxito y varios intentos de sentar de nuevo al Sim. El último ScriptError de14:32 es un informe de correcciones de ErrorTrap; no se atribuye a una excepción del restaurante sin una pila que lo demuestre.

## Investigación original y video

Se decodificaron los13743 cuadros del video `2026-11-30 14-12-13.mkv`, de7:38, sin muestreo para el índice completo:16 hojas incluyen todos los cuadros, siete resúmenes a un cuadro por segundo permiten seguir el recorrido, y se extrajeron detalles a resolución original de saludo, menús y salida. Las miniaturas de cada cuadro sirven para continuidad temporal; los detalles finos se contrastan en los PNG grandes y en las rutinas, no se deducen de una miniatura de64píxeles.

La instalación local de TS2 Legacy EP9 conserva los originales. Evidencias, desensamblados, GUID, cadenas, hashes y revisión visual: `D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2/`. Fuente de autoridad: `research/original_flow_contract.md`; conserva también las rectificaciones de inferencias iniciales.

- El podio `7F1F9E13`/`7F38AAD5`, el controlador `7F4178FD` (GUID CF331B75), el camarero `7FE2EAAA` y la social `7F264EB3` (GUID AF2F527E) coordinan el recorrido. La social conserva nombres internos genéricos pero su OBJD sí corresponde a Show To Table.
- El menú del camarero1002 no termina al construir sus entradas: su nodo92 exige que el atributo5 del controlador, In Use–Server, sea mayor que cero. Omitir esta condición al leer la rutina produce una interpretación incorrecta. No exige que la instancia actual de la cola sea una determinada clase del mod ni que el camarero pulsado sea el mismo que reservó la mesa.
- La búsqueda1005 selecciona automáticamente mesas en estado2 y libres. La rutina1018 reclama el controlador antes de encaminar al camarero, y1006 solo permite que el mismo propietario libere esa reclamación.
- La rutina1017 espera hasta diez ciclos. Si no recibe pedido, deja la mesa en estado5 y libera al camarero. El menú entonces ofrece «Pedir»; no debe relanzar la misma espera automáticamente para siempre.
- «Pedir»/otra ronda,1014, admite estados5/99, vuelve al estado2 y llama por nombre a CT–Start Dining (012F, índice5; operando de índice1-based6). El controlador2018/2016 vuelve a iniciar la acción de comer del grupo. No se confunde esa llamada con una rutina Get In solo por su nombre.
- Salir de Dining2017 ejecuta2042: estado99, liberación del camarero y del token/charla del comensal. No registra consumo ficticio ni paga automáticamente la cuenta.

El video confirma el orden de saludo, escolta y asiento; recetas en el menú radial «Pedir para mí…»/acompañante; toma de pedido posterior y servicio de comida. También muestra que el cliente puede levantarse, ir al baño y volver. No permite identificar por sí solo el bit de cancelación del motor ni si un camarero cortado por el borde de la imagen sigue atendiendo: esas condiciones proceden de las rutinas.

## Implementación

1. Las definiciones del restaurante se instalan también en Sims que todavía están fuera de un negocio. Sus Test filtran el solar, negocio, rol y estado actuales. Así un camarero que se cargó en su casa no llega sin las interacciones del restaurante. El registro elimina todas las definiciones propias anteriores y las recetas se expanden al abrir el menú, sin acumularlas.
2. La mesa conserva una reclamación de atención del camarero independiente de la clase de su acción actual. Se reclama antes de la ruta y se libera solo por el propietario. Las opciones de comida requieren esa reclamación; se mantienen las validaciones de visita, postura, rol y negocio.
3. Los platos aparecen directamente en ramas radiales para el Sim, acompañantes y grupo, con precio y señal de selección. Revalidar receta, carta y visita al pulsar; no abrir el selector modal para estas visitas. El selector anterior del propietario y clientes NPC se conserva.
4. Al terminar los diez ciclos sin pedido, finalizar la ventana de atención en estado5; «Pedir» permite reanudar. No repetir automáticamente ni inventar comida consumida para habilitar las opciones.
5. La espera de mesa puede cancelarse. No imponer de nuevo un asiento a un visitante que se levanta durante la espera o el servicio. La cancelación dirigida pasa a99, conserva alimentos realmente servidos y deuda, y permite pagar, irse sin pagar o pedir otra ronda. Un relevo de acciones por StageComplete no es una cancelación del jugador.
6. Reanudar explícitamente una comida puede recuperar las sillas e iniciar el asiento sin repetir el saludo del recepcionista. Limpiar los restos mediante la interacción nativa y conservar el importe de rondas anteriores, sin marcar los platos como comidos.
7. El saludo pasa por OriginalBusinessSocial y su receptor social nativo, igual que las sociales del mod ya aceptadas. Conservar los clips y roles originales; eliminar la colocación manual del par del restaurante. Confirmar HostWelcomed solo después de completar y revalidar ambos participantes. Las propinas, captura y bandeja conservan su recorrido.
8. El cupón de0.36.1 se conserva; un estado final5/99 puede condonar solo la cuenta efectivamente servida, sin simular consumo ni generar recompensas de comida.

## Verificación y límites

Los verificadores dirigidos ejecutan las definiciones y controladores productivos con fronteras nativas explícitas. Deben rechazar la versión0.36.1 que no registra opciones en un Sim fuera de un negocio, el saludo manual y las regresiones de reclamación/selección/cancelación. La compilación usa las DLL reales de TS3; la regresión completa sigue siendo obligatoria antes de empaquetar.

El manifiesto de entrega registra los resultados finales y compara los7063 recursos: cambiar únicamente DLL y23 STBL principales (seis mensajes); conservar todos los modelos, CLIP y JAZZ y las69 STBL auxiliares. Respaldo completo0.36.1. Instalar un único paquete, solo con TS3 cerrado.

Las pruebas aisladas y el desensamblado no ejecutan el mezclador de animación, rutas, menú radial ni persistencia nativos. La corrección queda como candidata hasta comprobar en TS3 el saludo, asiento, opciones del camarero, selección directa, expiración/reanudación, consumo, cancelación y cuenta. No declarar equivalencia visual1:1 ni estabilidad nativa por el número de pruebas.
