# Bolsas, retorno a espera y ventas — 0.34.1

Corrige regresiones de la candidata 0.34.0 a partir del vídeo `2026-11-09 22-01-26.mkv` y las trazas conservadas en `D:/TS3_Modding_Build/OFB/retail_motion_recovery_0_34_1/`. Las pruebas locales no ejecutan el render de TS3; la comprobación visual de esta candidata queda pendiente.

## Comportamiento original de la bolsa

TS2 mantiene el objeto en la mano mediante una animación superpuesta. El objeto de bolsa, GUID D074F390, grupo 7F7C4C6E, tiene `CT - Do Anim`: su nodo 3 usa Animate Overlay (006B). El controlador de clientes 7FDE81DC incluye `Bag - Reapply Carry` (2021), invocado después de `Animate - Wait In Line` (201A, nodo 18). Las llamadas y hashes originales están en `research/original_bag_behaviour.json` de la etapa. No se sustituye esta lógica por abandonar o destruir la bolsa para examinar otro producto.

El mod ya utiliza un controlador separado con máscara del brazo derecho y prioridad CarryRight 30000; los cuerpos nuevos usan Normal 10000. La reparación conserva esa máscara, sus clips, la malla y el punto de sujeción. Impide que los controladores corporales nuevos consuman los orígenes de la postura o interrumpan la capa de transporte.

## Fallos y corrección

- **Venta básica:** en la traza, secuencias 554/591/592, se cancela el Browse anterior, aparece `targetExit=CanceledByScript` y la venta falla con `nativeResult=None`, antes de sincronizar. `OriginalCanBegin` valida al actor y el contexto sin usar las marcas de salida de la acción anterior del cliente. La inicialización nativa del nuevo receptor conserva su responsabilidad; después se verifican las cancelaciones e identidad del receptor. No se borran globalmente las marcas de salida ni se convierte un fallo de ruta en una venta.
- **Bolsa y T-pose:** los grafos corporales nuevos se adquieren con `UseActorBridgeOrigins=false` antes de enlazar actores. `BusinessAnimationHandoff` mantiene preparada la espera corporal bajo la escena y la bolsa antes de retirar el cuerpo. `ShoppingBagPosture.Idle` inicializa Standing cuando falta y devuelve sus flags nativos sin UseInterrupt. Así no se queda solo una máscara de brazo sobre un cuerpo sin animación ni se entrega al controlador corporal el origen de transporte. La liberación excepcional no solicita animaciones desde finally.
- **Prendas y otras posturas:** la ruta de Standing sigue delegando al controlador de prendas ya aceptado; las posturas sentadas y ajenas no se reemplazan por Standing. No se modifica la implementación de ropa/probadores ni las escenas confirmadas de Contratar y ¡Somos una piña!.
- **Altura:** la selección low/med/high usa la diferencia vertical Y. Usar Z confundía la distancia horizontal con la altura y podía elegir otro grupo de animaciones al cambiar de lado del expositor.
- **Textos:** se restauran 32 literales UTF8 a sus claves existentes. El localizador numérico y las 23 tablas STBL permanecen idénticos. No se añade texto sin localizar ni se cambia el idioma de la instalación.

## Comprobaciones

La DLL compila contra las bibliotecas reales de TS3. El protocolo social ejecuta 14 comprobaciones, incluida la reproducción de una cancelación antigua de Browse y una cancelación auténtica del receptor nuevo. El cuerpo/bolsa ejecuta 16 comprobaciones del código real con fronteras nativas simuladas: espera ausente, conservación del brazo y postura, cancelación, cambio de mundo/postura y alturas sobre Y. Cinco controles negativos reintroducen el rechazo antiguo, doble finalización, puente corporal inseguro, eje Z y omisión de la espera bajo la bolsa; las pruebas los rechazan.

El gate general conserva las 59 suites. El paquete sustituye únicamente S3SA: los otros 5478 recursos, incluidos todos los CLIP/JAZZ, modelos, materiales, interfaces y 23 STBL, deben coincidir byte por byte con 0.34.0. Los informes no certifican el mezclado visual, los contactos ni el planificador nativo del juego.
