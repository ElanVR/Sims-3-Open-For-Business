# 0.14.2 candidata — interés de compra y simoleón

La barra representa el interés de comprar el producto (o de aceptar comer en el restaurante). **Nunca representa la paciencia de la cola.** Los valores y reglas existentes de interés, precios, fidelidad y paciencia se conservan.

## Cambios

- Mesh original `buyBarSimolean_tslocator_gmdc`: 587 triángulos; CRES y TXMT originales de EP3. Verde original (0.25, 0.8, 0.38), sin textura ni sombra heredada del objeto donante.
- Rig y animación de objeto privados de TS3: una revolución completa cada dos segundos. Se une al slot FXJoint_0 de la barra nativa y gira sobre su propio eje. No modifica las animaciones del cliente, cajero, caja, billete o bolsa.
- La barra y el símbolo aparecen durante la consideración activa de mercancía o carta. Se retiran al decidir comprar/rechazar, entrar en la cola, completar la compra, abandonar, cancelar o destruir el Sim. Al retomar una consideración todavía sin decidir pueden volver a aparecer.
- El medidor hereda ProgressMeter: la limpieza nativa al terminar su interacción destruye también el símbolo. No reemplaza ni actualiza barras de habilidades ajenas.
- Al salir del mundo se destruyen los objetos privados y se libera el driver sin esperar una transición Exit. Al cargar se limpian objetos privados guardados; el interés se reconstruye desde la lógica existente de la visita.

## Investigación primaria

Lectura local de TS2, sin dumps completos: Overhead Meter (grupo 0x7FAD4376), STR# 0x85 (`skillMeter`, `buyBar`, `learningMeter`) y primitivas globales Track Custom / Update Custom / Stop; Browse de clientes (grupo 0x7F4A60B2, BHAV 0x1006) termina explícitamente su medidor de compra antes del flujo siguiente. Los recursos originales y la decodificación están en `research/customer_indicator`.

En TS3 se interpretaron ProgressMeter.ShowProgressMeterBase, CleanupProgressMeter, Dispose, el rig nativo, su slot FX y el clip real `a_skillMeter_start_skillMeter`. El símbolo se coloca encima del extremo superior de la cápsula abierta mediante su rig e inversa de skin; no se reposiciona manualmente en cada tick.

Dos errores previos corregidos: WaitingForCheckout mostraba QueuePatience con esta misma barra; Completed/Leaving retornaban antes de Hide. Además, Stop dependía de que la visita siguiera en la lista de sesiones y no podía limpiar entradas huérfanas.

## Verificación y límites

Compilación real .NET 3.5/GAME. 56 suites locales; 57 comprobaciones nuevas de vida útil y 1.359 de recursos. Se ejecutan los métodos de producción de decisión, comienzo de checkout, actualización y destrucción con dobles del motor. Auditoría independiente del mesh serializado, skin, dos LODs, shader, componentes Animation/Sacs, referencia de factory y CLIP/Jazz. Los 943 recursos anteriores que no son script se conservan byte por byte.

`Vista_estatica_simoleon.png` es una vista del mesh exportado, **no una captura de TS3**. No se ha ejecutado ni controlado el juego. La altura, visibilidad, anclaje del slot y reproducción real requieren la prueba del usuario. El material se adapta al shader SolidPhong de TS3; aún no reproduce exactamente el cel outline/camera light de TS2. El periodo de dos segundos es una adaptación: no se ha recuperado el reloj del efecto original.

## Prueba en TS3

Reinicia el juego después de instalar. Abre un negocio y deja que un cliente examine mercancía: la barra debe aumentar con su interés y el § debe girar encima. Al coger el producto ambos deben desaparecer; en cola, durante el pago y después del pago deben permanecer ocultos. Si considera otro producto nuevo, sí puede tener una barra nueva. Comprueba también un cliente que rechaza comprar y un cliente de restaurante que acepta la carta.

No necesitas comandos nuevos. Si algo falla, usa `ofbtest dump` para tienda o `ofbdine dump` para restaurante, cierra normalmente y ejecuta `Recoger_diagnostico.cmd` de esta release. Los fallos de dibujo se registran con prefijo `PurchaseInterest` y no se convierten en errores de transacción.
