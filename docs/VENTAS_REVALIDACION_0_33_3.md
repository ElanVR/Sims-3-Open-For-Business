# Revalidación de ventas: 0.33.3

El usuario confirma que 0.33.2 sigue cancelando Manipular y Venta básica. La sesión nueva está preservada en `D:/TS3_Modding_Build/OFB/social_sync_0_33_3/session`, con hashes de los tres exports y dos informes ErrorTrap. No se sobrescriben los informes anteriores.

## Evidencia y causa

En los exports hay tres intentos incompletos de Manipular y uno de Venta básica. Todos completan `BUSINESS_SOCIAL_PREPARED`, crean el receptor y llegan al hook con `actorExit=CanceledByScript`, `targetExit=None`, resultado final `CanceledByExitReason`. No hay entradas ERROR en esos exports. ErrorTrap contiene correcciones de objetos, no una excepción de este flujo.

La compra de los 25 niveles de extras sí aparece, con los cinco niveles de cada rama y 37 puntos restantes. El estado posterior conserva `5,5,5,5,5`. Eso acredita adquisición/persistencia del estado observado, no ejecución de cada efecto.

La corrección anterior solucionó un orden de cancelación peligroso, pero no la revalidación posterior. `SocialInteractionB.Test()` vuelve a ejecutar `LinkedInteractionInstance.Test()` antes de aceptar al receptor. Mientras se acercan, `RetailConsideration.BeginSales` pone `Ready=false` y el cliente deja de ejecutar Browse. `Definition.Test` exigía otra vez `Considering=true`, por lo que invalidaba su propia oferta. La limpieza nativa de una interacción enlazada cancela a su pareja. El mismo problema afecta la ayuda, cuyo Test exige estar todavía en WaitForHelp, y la consideración del ticket.

La reproducción compila el Test real del receptor nativo y los métodos de producción de elegibilidad y propiedad de la oferta. Con Definition.Test exacto de 0.33.2 falla el primer relevo de Venta básica. Esta reproducción no ejecuta rutas ni animaciones de TS3.

## Cambio acotado

La definición permite conservar la oferta solamente a la instancia BusinessSocial que está ejecutándose en el vendedor, usa esa misma definición, tiene ese cliente como objetivo y conserva su reserva, recibo, producto, generación y visita válidos. El producto debe seguir disponible y su expositor existir en el mismo solar. Para tickets se consulta la reserva viva de su máquina; para ayuda sin producto se conserva NeedsHelp.

Esta validez permite superar la revalidación nativa durante el acercamiento; no cambia `Considering`, no activa antes la barra, no ignora el Test nativo y no fuerza el resultado de venta. Nuevas opciones de menú y otras instancias no pueden apropiarse de una reserva en curso. Se mantienen permisos, niveles de insignias/extras, precios y probabilidades.

Solo cambian Bootstrap (versión), BusinessSocial y TicketBrowsing. Las bolsas y demás correcciones de 0.33.2 permanecen idénticas. El paquete debe sustituir únicamente S3SA: los otros 5093 recursos y las 23 STBL se conservan byte por byte; no hay textos nuevos que localizar.

## Comprobación

`tools/verify_social_sync_0333.py`: 98 comprobaciones del Test enlazado para Venta básica, Manipular, Descuento, Venta agresiva, Deslumbrar, Ayuda y ticket; negativos por recibo, producto vendido/cambiado, expositor destruido, cierre, checkout, generación, definición ajena y Test nativo rechazado. Repite la definición 0.33.2 como control negativo. Añade las 53 comprobaciones existentes de postura/relevo y 78 de efectos/influencia, con sus controles negativos.

Además se exige compilación contra las referencias reales y las 59 suites generales. Los métodos probados son reales, pero los límites de motor están simulados: falta confirmar la conversación completa y sus efectos en TS3.
