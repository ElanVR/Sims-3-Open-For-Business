# Electrón-Ticket — apertura y rechazo, candidata 0.30.13

## Evidencia y causas

El archivo de la sesión del usuario se conserva, con su hash, en
`D:/TS3_Modding_Build/OFB/ticket_lifecycle_0_30_13/research/`.
El negocio del solar 7787005349454404512 aparece registrado con `open=False`
incluso después de activar `admissionEnabled=True`. No se capturaron eventos
de consideración o rechazo de entrada en ese archivo; el segundo fallo se
diagnostica mediante el código y se reproduce en las pruebas de control.

La interacción de creación de la máquina llamaba solamente a `Market.Create`.
Ese método registra el negocio cerrado deliberadamente. El teléfono también
fijaba el precio y llamaba a `Market.SetOpen`, que prepara la sesión de negocio,
el personal y la llegada de clientes.

El rechazo quedaba en `VisitData.AdmissionLeaving`. Al retirar esa visita antes
de que el Sim terminara de salir, tanto el observador de visitantes como el
reclutador podían admitirlo otra vez. Además, el `finally` de un `TicketUse`
anterior podía borrar la decisión de salida o la próxima acción de su sucesor.

## Corrección

- `BusinessUI.StartBusiness` comparte la secuencia registro → precio normal →
  apertura → HUD entre teléfono y Electrón-Ticket. Conserva las comprobaciones
  de propiedad y duplicados de `Market.Create`. El teléfono sigue limitado al
  negocio en casa; la máquina puede actuar en el solar comunitario propiedad
  del hogar. La creación no activa por sí sola el cobro de entrada.
- `AdmissionRefusals` conserva el rechazo de los clientes no seleccionables
  durante su visita física, incluido el camino de salida. Se comprueba en la
  observación del solar, la admisión, el reclutamiento, la puerta comercial y
  la cola de compra. No se repite la penalización de fidelidad.
- La lista se limpia al detectar que el cliente ya no está en el solar, incluso
  si se ha eliminado la última máquina. No se
  impone un plazo de descanso. El Sim puede volver a considerar el servicio
  durante una visita posterior. Se inicializa si falta en una partida antigua.
- La salida ya decidida tiene prioridad sobre el apagado de la máquina. Una
  renovación rechazada conserva la liquidación de compras o restaurante en
  curso antes de salir. La autorización de acceso gratuito puede retirar la
  negativa, y el jugador mantiene el control de los Sims seleccionables.
- Una limpieza tardía solo modifica los campos de reintento si todavía posee
  `AdmissionAction` después de liberar la salida nativa; nunca escribe `AdmissionLeaving=false` sobre el sucesor.

Se mantienen la consideración junto a la máquina, las ventas, el descuento,
la tarifa aceptada, la impresión, el cobro por hora y la suscripción de pareja
de la 0.30.12. La referencia original y sus límites se documentan en
[Electrón-Ticket 0.30.12](ELECTRON_TICKET_0_30_12.md).

## Verificación

`tools/verify_ticket_lifecycle_0313.py` compila los controladores reales y
extrae los métodos reales de teléfono/creación. Ejecuta los 45 casos del flujo
0.30.12 y 29 casos de creación, rechazo, salida, nueva visita y limpieza tardía.
Cinco controles negativos deben fallar al restaurar la creación antigua,
desactivar el registro de negativa, restaurar el `finally` antiguo, omitir la
limpieza sin máquinas o capturar la propiedad antes de la salida nativa.
Las llamadas nativas del motor son dobles explícitos.

La entrega exige compilar los 179 archivos contra las referencias reales de
TS3, pasar las 59 suites obligatorias y verificar el paquete completo. Solo
cambia S3SA; los 4655 recursos restantes, incluidas las 23 tablas de idioma,
permanecen idénticos. Se reutiliza la clave localizada `Negocio de {0}`.

Las pruebas locales no confirman las rutas o la autonomía ejecutadas por TS3.
Hace falta comprobar la candidata en el juego.

## Comprobación en partida

1. Crear un negocio nuevo desde Electrón-Ticket y activar el cobro. Debe estar
   abierto y recibir clientes como uno creado por teléfono.
2. Provocar un rechazo: el cliente debe perder fidelidad una vez y retirarse,
   sin empezar otra consideración en esa visita, incluso con varias máquinas.
3. Confirmar una entrada aceptada, una venta durante la consideración y una
   renovación, para comprobar que continúan funcionando.
4. Si falla, activar `ofbdebug on` antes de reproducirlo y conservar el archivo
   persistente `OFBDebug_Export_*.xml`.

Los negocios antiguos registrados cerrados no se abren automáticamente al
cargar: también pueden estar cerrados por decisión del jugador. Para uno ya
creado por la versión anterior, usar «Abrir negocio» una vez.
