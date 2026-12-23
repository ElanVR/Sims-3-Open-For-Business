# Bolsas, fila física y sombras — 0.9.1

## Causas encontradas

El código de TS3 `InteractionQueue.PutDownCarriedObjects` inserta obligatoriamente «Dejar» después de una interacción cuando hay un objeto en la mano y la postura no satisface `CarryingObject`. La 0.9.0 iniciaba el gráfico de animación, pero no instalaba una postura de transporte. Por eso no todas las bolsas tiradas eran consecuencia de distracciones ni de la paciencia del cliente.

El cambio al modelo Pile solo se hacía en el abandono programado. Las caídas realizadas por el propio motor conservaban Carry. Además, quedaban grupos DropShadow y banderas ShadowCaster del objeto de base en los modelos convertidos. La sombra de esa base no corresponde a los objetos de TS2.

## Correcciones

- Postura persistente derivada de `SimCarryingObjectPosture`, con el contrato nativo para transiciones con precondiciones nulas. Permite mantener la bolsa durante consideración, ayuda, venta, espera y abandono. Las actividades externas incompatibles conservan su transición nativa de soltarla. El pago elimina la bolsa y restaura la postura anterior.
- Notificaciones nativas de parentado y desparentado, diferidas hasta que el motor termine de mover el objeto: Carry si está en un Sim, Pile cuando está apoyado. Una caída temporal conserva los artículos pendientes en la visita; solo el abandono mueve la propiedad a la bolsa. La recuperación de una bolsa caída usa recogida y ruta nativas.
- Un bloqueo equilibrado de autonomía local mientras un cliente no controlable tiene mercancía pendiente o un pago reservado. Se impiden distracciones y conversaciones ordinarias entrantes, conservando emergencias, órdenes del jugador y las interacciones del negocio. Se libera al pagar, abandonar, quitar la visita o reiniciar el Sim. La autonomía de clientes jugables no se bloquea.
- Una interacción de espera continua, con posición FIFO recalculada cuando desaparecen clientes delante. La espera termina al reservar el pago, abandonar la cesta, destruir la caja, abandonar el solar o cambiar de mundo. Ya no se abre un hueco de autonomía entre esperas de dos minutos.
- Los 26 modelos de carteles y bolsas conservan su geometría visible y materiales, pero desactivan los grupos de sombra de la base y su bandera de proyección. Se desactiva también la sombra plana en ejecución. Esta revisión no añade nuevas sombras personalizadas.
- Si falla la animación SACS de abandonar una compra, se coloca una Pile recuperable con una sola copia de los artículos. Un error al salir del gráfico de transporte tampoco impide devolver la mercancía. Las excepciones se registran; no se afirma que sus clips nativos estén validados en TS3.

## Evidencia de la partida y alcance de las pruebas

El registro NRaas del 8 de octubre de 2026, 21:17:41, incluye un `SacsErrorException` en `CarrySystem.FinishPutDown`, durante «Dejar». Otro registro, 21:17:29, indica `FailedBecauseDestinationPortalLocked` al dirigirse a caja. Esta revisión no desbloquea puertas elegidas por el jugador. Se añade el resultado de las rutas de la fila a los registros para detectar ese caso.

Compilación contra las DLL instaladas de TS3, pruebas de la postura y de las interacciones con dobles del simulador, pruebas de propiedad de las bolsas y comprobación de todos los grupos de dibujo. Estas pruebas externas no sustituyen la comprobación de apariencia, animación y movimiento real dentro de TS3.

## Prueba manual

En una copia de la partida, abre el negocio y mantén un cajero atendiendo. Observa a un cliente comprar varios artículos: debe conservar la bolsa entre compras. Con varios clientes pendientes, deben esperar en una fila y avanzar hasta pagar. La bolsa desaparece tras el pago.

Para probar abandono, deja una caja sin atender y espera a que se agote la paciencia. Debe quedar Pile y el empleado de limpieza debe poder recogerla, conservando la recuperación de los artículos. Comprueba también los carteles de suelo, pared, techo y encimera a distintas distancias: no deben mostrar los rectángulos heredados.

Los identificadores de los objetos siguen siendo los mismos. Reiniciar TS3 carga los recursos nuevos para los objetos existentes. Las bolsas antiguas aún asociadas a visitas activas se sincronizan; no se asignan automáticamente cestas a objetos huérfanos sin datos de propiedad.
