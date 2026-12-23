# Clientes de peluquería: consideración local y espera — 0.28.9

## Causa del comportamiento anterior

`SalonService.Request` llamaba a `SalonBrowsing.Ready` desde el tick del
negocio, sin encolar una interacción que acercara al cliente al sillón.
Cada llamada avanzaba el interés y diez minutos ficticios de evaluación.
La barra se identificaba por el producto elegido, sin exigir que el cliente
estuviese ejecutando esa evaluación. No había una acción local que
protegiera esa fase frente a la autonomía y las conversaciones ajenas.

Las fórmulas de compra estaban trasladadas; faltaba su contexto de ejecución.

## Contraste con el original

La auditoría está en
`D:/TS3_Modding_Build/OFB/salon_browse_0_28_9/original_browse_audit.json`.
Conserva TGIs, nodos, operandos y hashes de 21 recursos originales EP3/EP9,
cuatro registros SLOT y 54 animaciones genéricas originales.

| Paso original | Evidencia |
| --- | --- |
| El cliente considera el sillón | Chair1012 llama Shops1006; este llama el `CT - Custom Route` Chair1018 |
| Primero se acerca y mira hacia el sillón | Chair1018: ruta global35 y Turn Towards Stack Object |
| Después comienza la barra | Shops1006: Browse Start, CustomerInterestLevel y Track Overhead |
| Solo avanza durante la evaluación | Cada actualización sigue a Animate Browse; el tiempo viene del temporizador de esa secuencia |
| Compra al alcanzar 99 | Chair1012 pasa entonces a Look For Makeover100F |
| Espera antes de solicitar el servicio | 100F llama Wait1004; después solicita Maker/Makee |
| Considerar no bloquea exclusivamente el sillón | Shops1006 omite la rama Set In Use para esa petición del salón |

El destino es **el sillón**, no el estilista. El estilista interviene al
resolver el servicio tras la decisión de compra.

Los números 35 y 10 son registros de la tabla global de rutas de TS2,
no índices de slots locales del modelo ni de los RSLT de TS3. La zona35
busca entre 2 y 3 unidades, mirando hacia el objeto; la zona10 de espera
permite entre 2 y 5. Se usa la ruta radial nativa de TS3 hacia el sillón,
con orientación y colisiones normales, para permitir destinos alternativos.
No se añade un giro posterior ni se modifica ningún slot o modelo.

Para interpretar los operandos se contrastó el código primario de
[PJSE](https://github.com/frankwilco/PJSE/blob/master/pjseCoderPlugin/SimPe%20BHAV/BhavOperandWiz0x002d.cs)
y el lector SLOT de SimPE, archivados con URL y hash en la auditoría.

## Interacción y propiedad de la visita

El despachador ahora encola una petición de consideración. La petición
posee temporalmente `Pending` y `NativeAction`, protege la actividad del
NPC y enruta antes de publicar o avanzar la barra. La barra requiere que
esa misma acción esté ejecutándose y haya llegado al sillón.

Al alcanzar 99 se mantiene la misma acción durante la espera. El servicio
solo toma sus reservas de sillón, estilista y recibo al comenzar su ciclo
emparejado. El relevo libera únicamente la propiedad de la consideración;
su limpieza no puede borrar el nuevo `SalonMakeover` ni un recibo distinto.

Una oferta del salón puede relevar una consideración indecisa, sin usar
una cancelación del cliente. Durante esa conversación la oferta conserva
su propia reserva de actividad, protegida también entre ticks del negocio.
Al rechazarla se puede retomar el mismo interés; al aceptarla se encola
la petición de servicio. No se permite ese relevo para un cliente que ya
decidió, una petición manual, otro sillón o un servicio en marcha.

Se mantienen las reglas de interés, la decisión99, el límite15 y el
contador acumulativo de cinco resultados no positivos. El tiempo de
interés se acumula con el tiempo simulado transcurrido durante los ciclos
locales terminados, excluyendo rutas y conversaciones externas. El cierre,
cancelación, fallo de ruta y cambio de mundo liberan la actividad sin cobrar.
Un intento autónomo abortado no se reinicia indefinidamente en cada tick.

## Alcance y verificación

La integración conserva los gestos de espera de TS3; no importa en esta
entrega los clips genéricos `a-browse-*` de TS2. Tampoco copia literalmente
el buscador de rutas ni su sistema de posturas: adapta sus zonas y el orden
de ejecución al motor de TS3. Por ello no se presenta como una reproducción
visual íntegra 1:1. Las animaciones del servicio y el editor de apariencia
aceptados permanecen intactos.

Las pruebas específicas ejecutan el despachador, la petición, el interés,
la espera y el relevo reales contra fronteras nativas explícitas. Cubren
rutas fallidas, ticks simultáneos, dos clientes, cancelación, generaciones,
recibos y sucesores. Los controles negativos deben rechazar la ruta omitida,
la evaluación anticipada y la pérdida de protección del relevo. Se exige
además compilar contra TS3 y aprobar las 59 suites generales.

Solo cambia la DLL: los otros 4160 recursos se comparan byte por byte con
la 0.28.8, incluidas las correcciones del HUD. Las rutas, distancias visibles,
colas y sincronización completas requieren validación en el juego.
