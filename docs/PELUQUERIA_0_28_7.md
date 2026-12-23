# Peluquería: confirmación del aspecto y secuencia de animación — 0.28.7

## Evidencia de la sesión 0.28.6

Vídeo del usuario: `C:/Users/adaf2/Videos/2026-10-25 16-01-04.mkv`.
Se decodificaron sus 2448 fotogramas a 30 fps. La revisión usa hojas de
fotogramas consecutivos y ampliaciones de las discontinuidades; no es un
muestreo de un fotograma por segundo. El staging
`D:/TS3_Modding_Build/OFB/salon_video_0_28_7/video_review` conserva las
hojas, los intervalos examinados y el informe.

| Fotogramas, numerados desde cero | Observación |
| --- | --- |
| 746 → 747; 24,867 → 24,900 s | Ambos actores vuelven de golpe al comienzo del saludo y entrada al sillón |
| 1024 → 1025; 34,133 → 34,167 s | La clienta ya sentada vuelve a la pose de entrada y vuelve a sentarse |
| 1367; 45,567 s | Aparece el editor de apariencia |
| 1950; 65,000 s | Se cierra el editor tras confirmar; la clienta no conserva el cambio |

Los registros originales están copiados en `original_logs/` dentro del
staging. La excepción conservada identifica `SalonAppearanceDialog.OnEnd`
→ `SalonAppearance.Copy` → `ClothingCollection.CacheName`: la copia del
atuendo confirmado pasaba una descripción de Sim nula. La captura del
editor convertía esa excepción en `accepted=False, cancelled=False`, y
el servicio terminaba como no completado. El resultado fallido utilizaba
otra rama y por eso sí podía terminar, como muestra y describe el usuario.

## Confirmación del editor

La instantánea elegida usa ahora `Customer.SimDescription` para generar su
nombre de caché. La copia conserva las partes, presets y tintes elegidos:
no vuelve a imponer el color de pelo anterior del cliente al duplicarla.
Se mantienen la transacción reversible, la distinción entre cancelar y
un error real, la captura anterior a destruir el modal y la liberación de
los atuendos temporales. El controlador del preview 3D no cambia.

La nueva reproducción incluye el método de producción `CacheName`, en
vez de un doble que toleraba el argumento nulo. El diálogo congelado de
la 0.28.6 falla en la confirmación con ese contrato; el corregido acepta
el aspecto y preserva su color. También se ejercitan la confirmación con
puntero, cancelar, mundo obsoleto, editor deshabilitado y rollback.

## Despacho de las fases

La silla de tatuajes nativa enlaza los dos Sims, entra con ambos y hace
las peticiones a través de `AnimateSim`. Su implementación real llama a
`RequestState("x", estado)`: un actor controla la escena unilateral con
sus actores y accesorios paralelos. El JAZZ del salón usa el mismo tipo
de escena unilateral. Las dos listas de raíces de cada decisión también
aparecen en grafos nativos; no se eliminan por considerarlas duplicados.

La 0.28.5 había sustituido el actor por una petición global para evitar
consumir el `BridgeOrigin` de Standing. El vídeo de la 0.28.6 invalida esa
solución como secuencia visual correcta. La 0.28.7 solicita las fases y
la única salida a través de `x`, siguiendo el contrato nativo, y desactiva
`UseActorBridgeOrigins` **antes de enlazar actores**. Así no registra ni
consume esos orígenes y tampoco hereda sus flags de espera o interrupción.

El controlador sigue usando Start1, Start2, Loop, Work1…Work4, Good/Bad y
una única salida compartida. Mantiene los 5/4/3/2 ciclos por insignia, el
cobro y el premio de insignia una vez. No se cambian los CLIP para ocultar
una repetición de despacho. Los diagnósticos de fases permiten contrastar
las peticiones con las entradas efectivas del grafo en la próxima sesión.
Los eventos de entrada y fin de clip se guardan en un historial acotado
de 512 entradas para `ofbcloth dump`; sus callbacks no escriben archivos
de forma síncrona durante la animación.

## Comprobaciones y alcance

La compilación usa las referencias reales de TS3. Las reproducciones
gestionadas contrastan el método nativo de petición, el actor de control,
el aislamiento de los orígenes y el ciclo de vida. El verificador del
editor reproduce la excepción que los dobles anteriores no detectaron.
Se requieren además las 59 suites generales y los verificadores de
peticiones, turnos de empleados, ofertas y transacciones del salón.

Solo cambia la DLL. Los otros 4160 recursos del paquete 0.28.6 se comparan
byte por byte: modelos, CLIP, JAZZ, materiales, swatches, layouts y recursos
del resto de negocios permanecen idénticos. El instalador requiere TS3
cerrado y guarda una copia del paquete y de `scriptCache.package`.

Los contratos nativos y las reproducciones locales no ejecutan el
despachador de animación ni el render de TS3. La versión se entrega como
candidata; la fluidez, el fin de servicio y la persistencia del aspecto
requieren comprobarse en el juego.
