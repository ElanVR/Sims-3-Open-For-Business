# Auditoría de diferencias restantes: restaurante como visitante — 0.36.2

La 0.36.2 no representa todavía una equivalencia funcional completa con TS2 Abren Negocios. Esta revisión compara las 284 fuentes exactas de la entrega instalada con las rutinas originales de la instalación local de TS2 Legacy EP9. Se releen BHAV completos, constantes, menús, Lua y terminales; las observaciones del video anterior no sustituyen esas condiciones.

**Alcance:** identificar diferencias; no se ha modificado, compilado ni instalado otro paquete. Las conclusiones de código no equivalen a una reproducción de todos los casos en TS3.

Los puntos A/B son diferencias demostradas del código. C distingue alcance NPC o circunstancias secundarias. D marca explícitamente una equivalencia que falta verificar en el motor.

| ID | Prioridad/alcance | Diferencia |
| --- | --- | --- |
| A1 | Alta | Cancelar y recargar puede volver a sentar al Sim |
| A2 | Alta | Falta Elección del chef antes de elegir nada |
| A3 | Alta | La carta ignora la capacidad de los cocineros activos |
| A4 | Alta | Se pierde la tarifa pública de los negocios sin dueño |
| A5 | Alta | El descuento mira al propietario en vez del recepcionista |
| B1 | Media | La recepción espera a todo el grupo delante del podio |
| B2 | Media | Falta una salida general de la espera inicial |
| B3 | Media | La actividad de mesa termina antes de pagar o cancelar |
| B4 | Media | Pago y cupón disparan propinas adicionales en visitas manuales |
| B5 | Media | Otra ronda pendiente restringe el pago de la cuenta anterior |
| B6 | Media | La velocidad de cocina no reproduce los ciclos por habilidad |
| B7 | Media | Un camarero puede capturar al cliente que intenta irse sin pagar |
| C1 | Adicional: NPC | El cierre y la espera fallida no terminan igual para clientes AUTO |
| C2 | Menor | Menú y vaso siguen un ciclo simplificado |
| C3 | Menor | Etiqueta y cargo pueden discrepar si cambia el precio durante la visita |
| D1 | Sin equivalencia nativa probada | No se porteó explícitamente la subcola de sociales de comida/booth |

## A1 · Cancelar y recargar puede volver a sentar al Sim

Flow.Recover cambia a Seating cuando falta asiento y no se terminó toda la comida, sin respetar el estado99 guardado. El controlador original no vuelve a iniciar Dining al cargar.

Código actual: [RestaurantFlow.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantFlow.cs:339>). Original: `7FDFFE55:2042; 7F4178FD:1013`.

## A2 · Falta Elección del chef antes de elegir nada

TS2 permite delegar la comida de todo el grupo desde cero. El mod exige seleccionar antes al menos un plato o agua.

Código actual: [RestaurantInteractions.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantInteractions.cs:69>). Original: `7FE2EAAA:1002 nodos88/46/89;1003;7FDFFE55:206D/202B`.

## A3 · La carta ignora la capacidad de los cocineros activos

En negocios con dueño, TS2 filtra mediante AllowFoodTest y la habilidad media de cocineros activos. El mod muestra todo lo incluido en la carta, aunque el cocinero no pueda prepararlo.

Código actual: [RestaurantInteractions.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantInteractions.cs:38>). Original: `7FE2EAAA:1002 nodos120–127;101C;ObjectScripts AllowFoodTest`.

## A4 · Se pierde la tarifa pública de los negocios sin dueño

El mod usa coste mayorista por porcentaje también en públicos. Con porcentaje100, el equivalente de Filet Mignon cuesta71 frente a25 de la tarifa pública original. No es un hallazgo aplicable a los negocios propiedad de otra familia.

Código actual: [RestaurantMenu.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/objects/menu/scripts/RestaurantMenu.cs:102>). Original: `7F1F9E13/7F38AAD5:1007/1020; BCON1004`.

## A5 · El descuento mira al propietario en vez del recepcionista

Ser amigo del recepcionista y no del dueño, o al revés, cambia qué descuento se obtiene. En público, OwnerSimId puede no resolver un Sim aunque exista recepcionista.

Código actual: [RestaurantAccounting.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantAccounting.cs:48>). Original: `7FD46CD0:0484;7FDFFE55:2046`.

## B1 · La recepción espera a todo el grupo delante del podio

El original atiende al solicitante y después inicia el asiento de integrantes válidos. El mod espera AtPodium para todos: un acompañante ocupado o atascado puede detener la recepción completa.

Código actual: [RestaurantReception.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/objects/host_stand/scripts/RestaurantReception.cs:22>). Original: `7FDFFE55:2004/2006/2012/2016;7F57A034:100B`.

## B2 · Falta una salida general de la espera inicial

WaitingHost/Reception pueden reintentar indefinidamente ante host ausente o rutas/saludos fallidos; la solicitud original tiene contadores y terminales. No confundir con los diez ciclos del camarero ya portados.

Código actual: [RestaurantReception.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/objects/host_stand/scripts/RestaurantReception.cs:22>). Original: `7FDFFE55:2004`.

## B3 · La actividad de mesa termina antes de pagar o cancelar

En TS2, el estado5 no basta para terminar Dining; DiningOver comprueba BillAmount=-1. RestaurantDiningWait acaba al WaitingBill, con lo que retira la actividad/conversación de restaurante antes de cerrar la cuenta. No se afirma que esto fuerce inmediatamente una postura de pie.

Código actual: [RestaurantNative.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantNative.cs:416>). Original: `7FDFFE55:2017/206D/205C`.

## B4 · Pago y cupón disparan propinas adicionales en visitas manuales

El mod puede reservar y ejecutar propina10–49 tras pagar/canjear. Esos puntos de entrada originales no llaman a TryToTip; el disparo automático contrastado pertenece al flujo AUTO. No significa que TS2 carezca de una interacción manual de propina.

Código actual: [RestaurantAccounting.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantAccounting.cs:53>). Original: `7FDFFE55:201D/205A/206E/2083/2098`.

## B5 · Otra ronda pendiente restringe el pago de la cuenta anterior

Después de pedir otra ronda, una deuda real arrastrada puede no poder pagarse o cubrirse con cupón en el podio hasta servir/terminar/cancelar. El Test directo original del podio no exige ese estado final.

Código actual: [RestaurantInteractions.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantInteractions.cs:74>). Original: `7F1F9E13:1005;7FDFFE55:201E/205B`.

## B6 · La velocidad de cocina no reproduce los ciclos por habilidad

El original usa un contador10/7/3/1 según Cocina en la preparación EP3. El mod reproduce una escena finita de una variante aleatoria sin pasar ese contador. No se equiparan duraciones exactas entre motores.

Código actual: [RestaurantServiceScenes.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantServiceScenes.cs:104>). Original: `7F2B8FB4:1007/1015;BCON1000`.

## B7 · Un camarero puede capturar al cliente que intenta irse sin pagar

El mod añade al camarero como respaldo si no hay recepcionista libre. La rama original contrastada exige el tipo NPC34 de recepcionista de servicio.

Código actual: [RestaurantFlow.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantFlow.cs:284>). Original: `7FC2FFB7:1000`.

## C1 · El cierre y la espera fallida no terminan igual para clientes AUTO

Faltan las salidas finitas originales por cierre o por agotamiento de espera AUTO. Puede afectar a la ocupación del restaurante, pero no se afirma que TS2 expulsara al visitante manual por cerrar.

Código actual: [RestaurantFlow.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantFlow.cs:194>). Original: `7FDFFE55:2029/2070/2072`.

## C2 · Menú y vaso siguen un ciclo simplificado

Una lectura por ronda y sorbos solo en WaitingFood a tiempos fijos sustituyen la mezcla original de menú, charla y vaso, también disponible antes de elegir.

Código actual: [RestaurantNative.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantNative.cs:398>). Original: `7FDFFE55:206C/2037/207B`.

## C3 · Etiqueta y cargo pueden discrepar si cambia el precio durante la visita

El texto radial usa el porcentaje actual del negocio, pero Quote usa el porcentaje capturado para la visita/comensal.

Código actual: [RestaurantInteractions.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantInteractions.cs:28>). Original: `7F1F9E13:1007/1020;7FE2EAAA:1002`.

## D1 · No se porteó explícitamente la subcola de sociales de comida/booth

TS2 valida Food–Social y Booth–Social como acciones de una subcola sentada. El mod usa conversación grupal nativa y permisos por participante. Hay una omisión del mecanismo explícito, pero no se ha probado cuáles acciones equivalentes sí ejecuta TS3.

Código actual: [RestaurantNative.cs](<C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/modules/restaurant/logic/RestaurantNative.cs:384>). Original: `7FDFFE55:2032/2033/2069/206B;GUID6F4D7D09/AF6C1193`.

## Pendientes que no se presentan como errores demostrados

- **Temporizador de240 minutos:** el controlador original tiene un mecanismo de retirada condicionado a referencias. No es una expulsión incondicional de toda comida al cumplir cuatro horas. Falta portarlo/contrastar su equivalente sin introducir ese comportamiento falso.
- **Multa200 al capturado:** el recorrido raw de0452 presenta una particularidad entre débito y creación de deuda. Está conservada en el informe de pagos como revisión adicional, no destacada como fallo confirmado ni convertida automáticamente en una modificación.
- **Todos sentados antes de preparar/servir:** existe esa condición en C#, pero aún falta contrastar todos los llamados originales para afirmar exactamente la diferencia en cada ausencia temporal.
- **Quality.Neutral de las recetas TS3:** hay que comparar los puntos/efectos originales con la adaptación de comida; no se concluye una equivalencia o un fallo únicamente por el nombre de esa calidad.

## Adaptaciones y partes que no deben confundirse con omisiones

Se conservan como adaptaciones documentadas las recetas/consumo nativos de TS3, el uso de su valoración de citas/salidas para el cupón y su transporte postal; no se presentan como identidad visual de TS2. La conversación grupal nativa requiere una comprobación adicional para certificar su equivalencia a las sociales de mesa.

Sí están presentes la selección parcial seguida de Terminar de pedir, agua, pedido grupal, conservación de deuda entre rondas, solicitud explícita tras agotar la atención y selección de una o dos mesas. Cobrar al abandonar el solar no se considera automáticamente erróneo: las rutinas originales de vehículo también invocan0452.

## Orden propuesto para una corrección posterior

1. Recuperación de cancelación/actividad de mesa y esperas de recepción: evitar nuevos bloqueos o reanudaciones no solicitadas.
2. Elección del chef, filtro de capacidad y coordinación del grupo.
3. Tarifa pública, relación correcta del descuento y condiciones de pago/propina.
4. Tiempo de preparación, salida sin pagar y ciclos/sociales sentadas.

## Evidencia conservada

Directorio: `D:/TS3_Modding_Build/OFB/restaurant_parity_audit_0362/`. Informes `ordering.json`, `seating_groups.json`, `money_exit.json`, `kitchen.json`; originales y hashes en `ordering_original_fresh.json`, `money_exit_original.json`, `chef_loop_tuning.json`. `baseline.json` identifica la versión/paquete y certifica las fuentes revisadas.

Los informes conservan desencadenantes, límites, instrucciones/nodos originales y líneas productivas. No se ejecutó una sesión nativa ni se repitieron las59 suites: no hubo cambios productivos.
