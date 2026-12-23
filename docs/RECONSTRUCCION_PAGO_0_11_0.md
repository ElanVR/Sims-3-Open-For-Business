# Reconstrucción de la interacción de pago — 0.11.0 candidata

## Evidencia que obliga a sustituir el flujo anterior

Los registros de la partida del 10 de octubre muestran dos problemas diferentes:

- **Emma Hatch, 01:25:52:** se cobró la compra, pero los eventos del cajero y del cliente llegaron con un desfase grande. La solicitud Money retornó antes de varios eventos reales del billete. El retorno de una solicitud global no acreditaba la finalización conjunta que suponían las pruebas anteriores.
- **Jared French-Frío, 01:26:24 y 01:26:51:** se recibieron los cuatro eventos del dinero, pero `Market.Sell` devolvió false. La versión anterior no registraba qué validación había rechazado la venta; esos XML no permiten atribuirlo a fondos, inventario, visita o caja.
- Otros registros posteriores contienen `FailedBecauseDestinationPortalLocked`. Son fallos de acceso al local, distintos del cobro después de una animación.

Las pruebas anteriores sustituían el planificador nativo por un entorno que completaba una solicitud global en conjunto. No reproducían el desfase observado en el juego. Sus conclusiones sobre sincronización quedan reemplazadas por esta revisión.

## Comparación con TS2 y los mecanismos nativos de TS3

En el original, el semiglobal de caja `7FDE81DC:2007 Interaction - Patron Buy` mantiene la cola, crea y retira la bolsa, sincroniza al comprador con el cajero, ejecuta `2017 Animate - Purchaser`, procesa las compras y actualiza presupuesto/propietario. Sus ramas de fallo y paciencia terminan o recuperan la compra; la animación por sí sola no prueba que se haya cobrado.

Se revisaron los archivos locales de `ShoppingRegister.BuyWithRegister`, `InteractionInstance`, `StateMachineClient`, `StylingStation`, `Inventory`, `SharedFamilyInventory` y `Household`. `AnimateJoinSims` solicita x sin espera y después y con espera. BuyWithRegister utiliza ese mismo orden. La estación de estilismo también mantiene dos interacciones vinculadas mientras una controla la escena.

La nueva implementación sigue ese contrato nativo con una pareja reservada del negocio. Se omite el examen de disponibilidad para una conversación ordinaria: un empleado protegido durante su turno debe poder cobrar. Se mantienen las rutas físicas y los límites de sincronización del juego.

## Código reemplazado

Se retiró la clase anterior de `Interactions.cs`, su método `RunAuthorizedCheckout`, `PostAnimation` y la sesión de pago de `TradeAnimationSession`. Los componentes nuevos son:

| Componente | Responsabilidad |
| --- | --- |
| Checkout | Interacción del cliente; única propietaria de animación y cobro. |
| CheckoutClerk | Interacción nativa separada del cajero; ruta, sincronización y espera del cliente. |
| CheckoutCycle | Identidad del intento, recibo y cesta; reserva hasta salir de la pareja. No persiste entre cargas. |
| CheckoutScene | Controlador compartido, fases finitas y accesorios; solicitudes x/y como en el helper nativo. |
| CheckoutResult | Resultado explícito: fondos, objeto, inventario, caja, visita, ruta, sincronización o animación. |

El recorrido es: comprobar cesta → vincular cajero → alcanzar posiciones → sincronizar Routed → comprobar otra vez → Start → fases finitas por artículo → Money → Exit y liberar controlador → transferencia/cobro atómicos → retirar bolsa → finalizar ambas interacciones → liberar reserva.

Los bucles por artículo dejaron de utilizar LoopAsNeeded y una espera independiente por minutos. El siguiente estado se solicita después de terminar la fase anterior. No se utiliza un temporizador para autorizar el cobro ni se espera un aviso terminal inventado.

Las esperas nativas de finalización están fuera de los bloques CLR `finally`. La limpieza en esos bloques no suspende el simulador. Una cancelación o ResetException también despierta a la otra mitad sin cobrar.

La cola nativa llama a `entry.Test()` antes de insertar la interacción. La nueva implementación publica la identidad del intento, la acción y su reserva antes de solicitar esa inserción. Si la cola del cliente o del cajero rechaza la acción, se libera la reserva y no se inicia la animación ni se cobra. Se prueba expresamente esta comprobación síncrona de la cola.

## Transacción y recuperación

La comprobación previa identifica compras inválidas antes de animarlas. La transacción vuelve a validar inmediatamente antes de mover mercancía y dinero, sin rutas ni diálogos durante el commit. Un recibo completado no puede cobrarse dos veces.

Cuando el inventario personal rechaza una transferencia, se permite el inventario familiar nativo si acepta el artículo y el original sigue en depósito. Si tampoco acepta la transferencia, se compensan los objetos ya movidos y los fondos. Se conserva la identidad del objeto original.

Un rechazo permanente no repite la animación. Los fallos transitorios tienen un máximo de tres intentos por cesta y luego utilizan el flujo existente de abandono y recuperación. Cada salida registra cliente, cajero, etapa, motivo, recibo y eventos. Este límite evita un ciclo interminable; no convierte una compra rechazada en una venta.

## Recursos preservados y alcance de las comprobaciones

La lectura final debe demostrar que sólo cambian el script y cuatro recursos JAZZ de pago. Todos los CLIP, mallas, rigs, materiales, texturas, recursos de bolsa, reposición, interfaz y fábricas deben coincidir byte por byte con 0.10.6. No es necesario vender y volver a colocar la caja.

Las pruebas ejecutan las clases nuevas con dos mitades programadas por separado y comprueban pago, cancelación, ruta fallida del cajero, ResetException, rechazo, cambio de cesta, intento obsoleto y limpieza. Las pruebas de Market ejecutan su código de comprobación y transferencia, con inventarios controlados. La auditoría nativa y la lectura de JAZZ verifican estructura y protocolo.

**No ejecutan el planificador CPP ni renderizan TS3. Esta versión sigue siendo candidata hasta observar el resultado real en la partida.** El motivo concreto de los dos rechazos antiguos de Jared sigue sin estar demostrado; los nuevos registros permiten identificarlo si se reproduce.

## Validación dentro del juego

Reiniciar TS3. Probar varias compras consecutivas con Esther/Jared y otros clientes, con un cajero empleado ajeno al hogar. Verificar que se animen cliente, cajero, caja y billete; que se cobre una sola vez; que se retire bolsa/postura; que ambos queden libres y avance la cola. Cancelar una compra y probar un intento nuevo. Confirmar también una reposición.

Si falla, adjuntar los nuevos ScriptError con versión 0.11.0: `Checkout cycle ended` incluye la etapa y el motivo, en vez del rechazo anónimo anterior.
