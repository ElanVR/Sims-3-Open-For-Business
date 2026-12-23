# Electrón-Ticket — candidata 0.30.12

## Investigación original

Se releen los BHAV originales de la instalación local de TS2 Legacy, EP9
`TSData/Res/Objects/objects.package`, y se conservan sus hashes y operandos en
`D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12/research/original.json`.
`tools/research_ticket_0312.py` reproduce esa lectura sin alterar TS2.
Se contrastan 66 rutinas, incluidos los grupos 7FE4C91E y 7FFA8BDF y el
Browse compartido 7F4A60B2. El manual de EA también describe el objeto como
cobro por tiempo de uso de las comodidades y de socialización:
[Readme de OFB](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/).

| Contrato de TS2 | Implementación |
| --- | --- |
| 7FFA8BDF:100C, controlador alternativo de visitantes | Descubrir clientes presentes y atender su entrada antes de la autonomía ordinaria |
| 7FE4C91E:1018, ruta personalizada; 7F4A60B2:1006, Browse | Acercarse a la máquina y orientar la atención antes de crear la barra |
| 7FFA8BDF:1002 y 1015 | Decidir sin reservar la máquina; reservar y usar la ranura solo al imprimir |
| Eventos 120/121/131 y 110/111 | Mantener pantalla y boleto de los recursos originales ya convertidos |
| BCON 1000 / 1001 y Lua de suscripción | Primera hora tras imprimir; renovación a 60 minutos; fidelidad +20/+10/-50 |
| 100A, GetSubscriptionPrice | Conservar la tarifa que aceptó cada cliente, incluido descuento negociado |
| 100D–1011 y lista gratuita | Eximir hogar propietario, empleados, roles de servicio y invitados autorizados |
| 1018 y On Delete | Sincronizar encendido entre máquinas; borrar la última detiene la entrada |
| 101F, Make Date Purchase | La compra del Sim seleccionable suscribe también a su pareja presente; cada presupuesto se cobra una vez |

La comparación numérica existente ejecuta 856 casos contra el Lua original.
Se mantiene la valoración original del equipamiento y la evaluación de la
experiencia por cambios de necesidades. Una visita pagada puede usar la
autonomía normal del solar; no se fuerza otra compra al terminar una actividad.

## Fallos corregidos

La máquina solo procesaba visitas que otro sistema ya había admitido. Los
visitantes naturales del mundo abierto podían quedar fuera. Además, el filtro
de cola exigía que no hubiera absolutamente ninguna interacción: una acción
autónoma o `VisitCommunityLot` ya llegado podía aplazar indefinidamente la entrada.

`TicketVisitors` incorpora visitantes humanos elegibles del solar y cede las
acciones autónomas ordinarias a la entrada. Conserva órdenes dirigidas,
trabajo, escuela, emergencias, necesidades y desplazamientos a otro solar.
El Sim jugable conserva la compra manual. Las máquinas nuevas siguen apagadas,
como en TS2; esta revisión no enciende las máquinas de una partida por sorpresa.

La decisión anterior empezaba antes de acercarse al aparato. Ahora la ruta de
examen precede a la barra; la ranura de impresión se reserva después. Las
ventas básica/agresiva, deslumbrar, descuento y manipular pueden actuar sobre
la entrada. El relevo conserva interés y tarifa, y el finally de una interacción
anterior no puede borrar la decisión de su sucesora.

OFBDEBUG añade estado de cada máquina, tarifa, interruptores del negocio,
descubrimiento, cola, bloqueos, consideración, venta y suscripción de la pareja.
Se sigue usando únicamente `ofbdebug on/off` y su archivo persistente.

## Verificación y límites

`tools/verify_ticket_flow_0312.py` compila los cuatro controladores reales de
entrada, los métodos de relevo social, las reglas y las transacciones. Comprueba
el flujo de llegada, ruta, decisión, impresión, cobro, renovación, apagado,
exenciones, cancelación, descuento y cita. Las llamadas de ruta, animación y
autonomía del motor son dobles explícitos. Un control negativo reproduce la
ausencia de descubrimiento de visitantes. Se ejecutan además las 59 suites
obligatorias y se verifica la DLL con las referencias reales de TS3.

Solo se reemplaza S3SA: los otros 4655 recursos, incluidos sombras, swatches,
animaciones, visor 3D, toldos y las 23 STBL, deben permanecer idénticos.
Los textos añadidos a rutas visibles reutilizan claves numéricas ya traducidas.

No se certifica una equivalencia visual o de motor 1:1 mediante estas pruebas.
TS3 carece de los motivos separados Comfort/Environment y de los bytes de
comodidad de TS2: se conservan los adaptadores documentados en 0.21.2. La
ruta de examen usa el sistema de rutas de TS3 alrededor del aparato. Las
órdenes del propietario conservan su ejecución inmediata; no se ha añadido
en esta revisión el gesto cosmético con el mando de TS2. El resultado nativo
requiere probar la candidata en una partida.

## Prueba en TS3

1. Abrir el negocio y activar el cobro en Electrón-Ticket. Dejar llegar un cliente:
   debe acercarse, considerar la entrada y, si acepta, imprimir y pagar una hora.
2. Realizar una venta o un descuento mientras decide; comprobar la continuación.
3. Comprobar renovación, cambio de tarifa, apagado y eliminación de máquinas.
4. Con una pareja en cita, comprar entrada desde el Sim controlado.
5. Si falla algún paso, activar `ofbdebug on` antes de reproducirlo y conservar
   el archivo `OFBDebug_Export_*.xml`; desactivarlo con `ofbdebug off` al terminar.
