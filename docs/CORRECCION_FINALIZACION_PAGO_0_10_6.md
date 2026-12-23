# Diagnóstico de la finalización del pago — 0.10.6 candidata

**Informe histórico reemplazado:** la prueba real posterior mostró desincronización y rechazos de Market.Sell. La solicitud global y los bucles temporizados se retiraron en [0.11.0](RECONSTRUCCION_PAGO_0_11_0.md). Las comprobaciones descritas aquí no certificaron el funcionamiento del pago en el motor de TS3.

## Evidencia real de 0.10.5

El vídeo Video-6.avi muestra la animación de cobro y después al cliente y al cajero esperando indefinidamente. El registro del 10 de octubre de 2026, 00:14:02 (Guatemala), identifica a Gabino Del Solar y Jennifer Martinez. Contiene `received=201,301,202,302`, `done=42207261`, ambos motivos de salida `None`, `allFinished=False` y una espera de 60.1074 minutos Sim. El intento anterior termina con cancelación del cajero a los 26 minutos, con la misma barrera incompleta.

La compra nunca llega a Market.Sell. El predicado de 0.10.5 sólo activa su booleano de finalización dentro del callback AnimationDone si en ese instante ya están presentes los cuatro eventos del billete y Ready es válido. Registra el aviso combinado pero lo descarta si falta cualquiera de esas condiciones; al cumplirse más tarde, no vuelve a evaluar el aviso. El XML no conserva el orden entre ambos canales de callbacks: ese orden se reproduce como caso de regresión controlado, y la nueva traza permite observarlo en el juego. Las pruebas anteriores exigían que los callbacks ya estuvieran completos y aceptaban incorrectamente el descarte como comportamiento esperado.

## Contrato nativo revisado

Se consultan StateMachineClient, ScriptCore.EventQueue, ShoppingRegister.BuyWithRegister y SocialInteractionA de las bibliotecas instaladas. RequestState(true, actor, estado) usa kRequestEmulateEdith: espera alcanzar el estado y terminar su animación, o el estado de reposo correspondiente; una interrupción o tiempo agotado produce una excepción. La entrega síncrona de eventos del script y la entrega normal de eventos SACS tienen canales distintos. El protocolo nativo no exige que los cuatro callbacks del dinero ya estén registrados dentro del callback AnimationDone.

También se comparan StylingStation y TattooChair: vinculan ambos Sims y su objeto al controlador, y sus helpers Animate/AnimateSim llaman RequestState con espera. Continúan con su resultado y la liberación de la pareja sin una barrera terminal adicional. Sus secuencias concretas difieren —la estación solicita x/y por separado y el tatuaje aplica cambios durante un bucle—; se usan como ejemplos del contrato de espera y limpieza, no como prueba de que el cobro del mod ya funcione en el simulador.

| Etapa | Comparación y cambio |
| --- | --- |
| Entrada y reserva | Autentica la visita, cliente, cajero y caja; conserva los controles del negocio. |
| Pareja y ruta | Sigue la pareja maestro/receptor de BuyWithRegister, con la ruta del mod y disponibilidad de empleado adaptadas. |
| Sincronización | Conserva StartSync, Routed y la espera del receptor durante el trabajo del maestro. |
| Animación | Una solicitud compartida por fase. Money se solicita con espera nativa; su retorno normal acredita la finalización. |
| Eventos del billete | Se comprueban independientemente de la posición del aviso final en la cola. No se inventan callbacks ni se cobra por tiempo transcurrido. |
| Transferencia y cobro | Market.Sell y Transaction conservan la transferencia real, validación y recibo que impide doble cobro. |
| Salida y bolsa | Se detiene y libera el controlador del pago antes de retirar la bolsa. FinishLinkedInteraction y WaitForSyncComplete mantienen el protocolo nativo. |
| Cancelación y reintento | Liberan la pareja y conservan la cesta pendiente; cada intento crea su propia sesión. |

## Cambio y pruebas

El booleano de finalización se establece sólo después del retorno exitoso de la solicitud bloqueante Money. El callback SACS se conserva como diagnóstico; no decide por sí mismo si la compra terminó. Los cuatro eventos originales del dinero y la validez de ambos Sims se comprueban por separado. El diagnóstico incluye orden, canal y fase de los eventos, y el resultado de la espera nativa.

La prueba de integración utiliza el código gestionado real de RequestState y EventQueue, con el motor y sus objetos sustituidos por un entorno controlado. Reproduce el fallo de la versión anterior y los casos de callbacks posteriores al aviso final, reposo sin aviso AnimationDone adicional, interrupción, cancelación y reintento. No renderiza ni ejecuta el simulador. Los informes acompañan al paquete.

La lectura final compara todos los recursos ajenos al script con 0.10.5. No se regeneran las animaciones, modelos, texturas ni la interfaz, y no hace falta reemplazar la caja para cargar esta revisión.

## Validación pendiente dentro de TS3

Reiniciar TS3 y completar varios pagos consecutivos, incluyendo Gabino o Esther y un cajero empleado ajeno a la unidad doméstica. Comprobar cobro único, transferencia de productos, retirada de la bolsa y liberación de ambos Sims. Cancelar un pago y comprobar el reintento. Confirmar también una reposición. Hasta observar esos resultados, la versión conserva el estado de candidata sin validación dentro del juego.
