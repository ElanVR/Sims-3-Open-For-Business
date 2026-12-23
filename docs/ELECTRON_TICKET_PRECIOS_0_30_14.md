# Electrón-Ticket — diálogo de precio, candidata 0.30.14

## Fuentes originales

El diálogo original `ABBA3900` contiene paneles distintos para un objeto, para
salarios y para porcentajes globales. El mod solo había portado el tercero.
Se conserva en `local_ts2_ui/screens.json` su árbol completo de 115 controles.
La nueva ventana usa el panel de objeto de 373 × 332, sus posiciones, el fondo
`ABBA2550`, las siete piezas `ABBA2505..ABBA2535`, las caras, el asterisco de
precio personalizado, la etiqueta, el campo numérico y las dos flechas.

La tabla original `53545223:FFFFFFFF:D8`, «EP3 - Dialog Strings», se recupera
de `EP9/TSData/Res/Text/Live.package`. Las seis frases de precio corresponden
a los índices 11–15 y 30. Se incluyen sus traducciones originales para 22
idiomas; el griego se traduce expresamente. La etiqueta corta «Precio» reproduce
la captura del usuario y tiene traducciones propias para los 23 idiomas.
Los índices, textos y hashes están en el staging versionado.

La identificación RTTI del ejecutable se investigó, pero el desensamblado
del código almacenado en disco no es una prueba utilizable de su controlador.
No se presenta como ejecución ni como verificación del C++ original. Las
franjas reutilizan `BusinessPresentation.PriceBands`, ya existente en el mod;
la base procede de `TicketVenueValue`. La aproximación de valoración del mundo
abierto se conserva. Esta revisión porta la interfaz y su ciclo de edición,
sin certificar una equivalencia de todos los cálculos nativos de TS2.

## Integración

- La interacción de tarifa de Electrón-Ticket abre `TicketPriceDialog`.
- Modo normal: imagen de la máquina, siete franjas con selección acumulada,
  cara correspondiente, nombre de categoría y precio actual.
- Modo personalizado: franjas desactivadas, cara de asterisco, etiqueta verde,
  importe editable y flechas de una unidad. El intervalo sigue siendo 1–999999.
- `TicketPriceChoice` mantiene un borrador independiente. Confirmar aplica
  importe y modo; cancelar descarta ambos. Un modo personalizado que coincide
  numéricamente con una franja sigue siendo personalizado al volver a abrir.
- Se comprueban otra vez generación, propiedad, negocio, máquina y solar antes
  de aplicar. La ventana libera su miniatura y su bloqueo al salir, cancelar o
  recibir una excepción durante el modal.
- Las tarifas de suscripciones ya aceptadas permanecen intactas. Se conserva
  el flujo de creación, consideración y rechazo de la 0.30.13, confirmado por
  el usuario antes de esta tarea. No cambia el panel de precios de mercancía.

## Verificación

`tools/verify_ticket_price_0314.py` compila el controlador y las reglas reales,
el `Ts2Skin` real y el árbol numérico de traducciones real. Carga el XML de
entrega, calcula puntos de clic a partir de los atlas originales y comprueba
114 condiciones de controles, borrador, cancelación, límites y limpieza.
Cinco variantes defectuosas deben fallar: sin máscaras, edición aplicada antes
de confirmar, confirmación caducada, pérdida de modo y aceptación de cero.

Se ejecutan 50284 comprobaciones del localizador numérico sobre las 23 STBL
de entrega, conservando todas las entradas previas y añadiendo siete por tabla.
También se exigen las 59 suites completas y compilación contra las referencias
reales del juego. Las llamadas de UI, objetos y miniaturas son límites nativos
simulados: no demuestran el dibujo del motor, el enfoque del editor o su entrada
de teclado en TS3. La lectura estática del panel se conserva en
`research/price_panel_static.png` y no sustituye esa prueba.

El paquete añade un LAYO y 59 PNG privados. Reemplaza únicamente S3SA y las
23 STBL ampliadas; mantiene idénticos los otros 4632 recursos, incluidas las
mallas, sombras, animaciones, compositores y los layouts anteriores.

## Prueba en TS3

1. Abrir «Establecer tarifa por hora» y comprobar imagen, título y precio.
2. Pulsar las siete franjas; comprobar cara, nombre y selección acumulada.
3. Entrar en personalizado con la etiqueta; editar el número y usar las flechas.
4. Cancelar y volver a abrir: la tarifa anterior debe permanecer.
5. Confirmar y volver a abrir: importe y modo deben mantenerse. Una entrada ya
   suscrita debe conservar su tarifa anterior.
6. Repetir apertura/cierre y probar otro idioma. Si falla, activar
   `ofbdebug on` antes de reproducirlo y conservar su archivo persistente.
