# Orientación de los toldos — candidata 0.27.1

El usuario confirmó que la herramienta 0.27.0 muestra el marcador, coloca toldos y no provoca el cierre del juego. Esta corrección conserva sus tres controladores y sus layouts exactamente; cambia la orientación de las piezas y su unión contra las paredes.

## Diagnóstico

La auditoría independiente leyó los 169 modelos activos, resolviendo también sus materiales MTST. Los 91 originales ya usan el marco `COORDINATES`, igual que los vestidores corregidos, los Sims y la caja: `(x,y,z)` de TS2 se transforma en `(-x,z,y)` de TS3.

Los 78 modelos privados añadidos para la herramienta recibieron otro giro de 180° después de una exportación que ya usaba ese marco. Por ello terminaron en `(x,z,-y)`, opuestos a las piezas originales. El verificador histórico comprobaba precisamente ese marco equivocado. La nueva comprobación vuelve a las coordenadas originales GMDC/CRES y al marco nativo.

Además, las máscaras de conexiones de `AwningGrid` seguían describiendo el marco antiguo. Por ejemplo, el borde alto/abierto de HCap está en el Y negativo original: después de `COORDINATES` está en el Z negativo de TS3. La lógica suponía Z positivo y dirigía el remate hacia el lado opuesto de la pared. El error afecta también a esquinas y uniones, aunque su modelo ya esté convertido correctamente.

## Corrección

- Se retira el giro extra de los 78 modelos privados, en ambos niveles de detalle, y de sus límites VPXY. Se examinan 234 recursos: cambian 227 y siete límites simétricos quedan idénticos. Se conservan materiales, UV, texturas, IDs, rig y demás dependencias.
- Las conexiones base usan ahora HCap/HCapPole `4`, QCap `12`, HCorner `6`, HExt `5`, HT/QT `11` y borde alto de QExt `4`. También se convierte la elección de diagonales de las uniones de tres lados. `TurnMask` y el sentido nativo de `SetForward` eran correctos y se conservan.
- Las superficies guardadas reciben una migración de orientación una sola vez. Se gira únicamente la raíz de los prototipos cuyo marco de conexión cambió; se conservan posición, casilla, modelo, estilo, ID y precio. No se crean objetos ni se mueve dinero. Las piezas simétricas, los soportes y los módulos individuales antiguos conservan su colocación.
- Los objetos nuevos se marcan con `ToolOrientationVersion=1`; al cargar de nuevo no vuelven a girarse. El campo nuevo es persistente y no sustituye ningún campo anterior. Las vistas previas guardadas mantienen su limpieza habitual.

Solo cambian cuatro fuentes de producción: versión, `AwningGrid`, recuperación/creación en `AwningBuilder` y el campo de orientación de `CommercialAwning`. Los tres controladores de UI de la 0.27.0 confirmada por el usuario conservan sus bytes. El paquete cambia 228 recursos contando S3SA y conserva los otros 3714.

## Evidencia y verificación

La etapa independiente es `D:/TS3_Modding_Build/OFB/awning_orientation_0_27_1`:

- `research/current_mesh_frame_audit.json`: comparación de los 169 modelos antes de corregirlos; 91 originales nativos y 78 privados en el marco contrario.
- `research/topology_contract.json`: medidas de 104 pares GMDC/CRES de los trece estilos y el contrato de `Quaternion.MakeFromForwardVector` de la DLL real de TS3.
- El mismo test de topología reproduce en 0.27.0 el error `HCap actual=1; wanted=4`. La versión corregida supera 3972 comprobaciones, incluidos giros, paredes y combinaciones de vecinos/diagonales. Se usa el Quaternion real, no uno simulado.
- `asset_verification.json`: lectura de ambos LODs de las 78 piezas frente a las posiciones originales convertidas. El verificador nativo confirma conservación de materiales, UV y componentes ajenos a la orientación. Las fábricas se ejercitan en una etapa nueva, sin sobrescribir los snapshots históricos.
- El constructor verifica migración, idempotencia, objetos nuevos, precio/ID/posición y ausencia de cobros; se mantienen las 515 comprobaciones de entrada con los XML reales, el escenario 0.22.1/actual, armario230 y las 59 suites completas.

Estas comprobaciones verifican recursos y lógica; no ejecutan el render del juego. La herramienta 0.27.0 sí tiene la confirmación visual del usuario. La orientación 0.27.1 queda pendiente de observar en TS3.

## Uso

Al reiniciar y cargar, los toldos creados con la herramienta anterior se corrigen sin tener que comprarlos otra vez. Para contrastarlo, dibuja un toldo junto a una pared y otro independiente, amplía un lado y observa las esquinas desde ambos extremos. La selección, el arrastre, los precios y Deshacer/Rehacer conservan el comportamiento confirmado de la 0.27.0.
