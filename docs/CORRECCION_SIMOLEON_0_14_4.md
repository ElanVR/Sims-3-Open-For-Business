# Simoleón de interés de compra — candidata 0.14.4

## Cambios

- Conserva el mesh original de TS2, sus 587 triángulos y el anclaje encima de la barra.
- Sustituye la rotación del objeto mediante Jazz por el shader nativo **Plumbob** de TS3. El renderer gira la geometría y sus normales alrededor del eje vertical; no necesita acciones del cliente ni un temporizador de script.
- El efecto original de EP3 especifica una vida de 3 segundos y una curva de 0 a 6.283 radianes. Se aplica `RotationSpeed = 2π/3` al shader de TS3, cuyo código compilado usa `GameTimeData.x * RotationSpeed`.
- Color verde más brillante, sin rebote, reflejo especular ni distorsión. TS2 utiliza luz de cámara y un material nocturno con verde 3.5. TS3 se adapta con Diffuse (0.35, 4, 0.65): su shader incluye un aporte mínimo de 0.2 del color, evitando depender únicamente de la iluminación de la habitación.
- Comparte el cambio entre tienda y restaurante. El indicador continúa representando interés de compra y se retira al decidir, entrar en caja o terminar la consideración del menú.

## Verificación y límites

Compilación contra las bibliotecas reales de TS3, 56 suites locales y auditoría de 1,385 comprobaciones sobre recursos, topología, anclaje, reloj original, parámetros del shader y ciclo de giro evaluado fuera del juego.

El paquete conserva 950 de los 953 recursos byte por byte. Cambian el script y los dos recursos del mesh del símbolo (MODL/MLOD). Se conservan los antiguos CLIP/Jazz privados como recursos sin uso; el script ya no los solicita. Ninguna funcionalidad de pago, reposición o restaurante cambia.

**Todavía falta validar su aspecto y velocidad en TS3.** El shader de iluminación de cámara y contorno de TS2 se aproxima con el material nativo de TS3; no se presenta como una reproducción idéntica del shader original. La lectura del efecto de TS2 está limitada al prefijo de la partícula hasta el nombre del modelo, y no interpreta el resto de la versión 8.

La evidencia reproducible está en `research/customer_indicator/native_plumbbob/rotation_evidence.json`, `Plumbob.vs.asm`, `Plumbob.ps.asm` y en `tools/research_glyph_rotation.py`. Se leen los archivos instalados sin modificarlos. La disposición de campos se contrastó con el [lector original de OpenTS2](https://raw.githubusercontent.com/LazyDuchess/OpenTS2/bdabb07f4689ed91803a3d86dcbc8870b8832878/Assets/Scripts/OpenTS2/Files/Formats/DBPF/EffectsCodec.cs).

## Comprobación dentro del juego

1. Reinicia TS3 después de instalar. No necesitas reemplazar productos, cajas ni carteles.
2. Observa un cliente considerando comprar o revisando la carta: el símbolo debe girar continuamente y verse verde brillante, también en interiores.
3. Comprueba que desaparece al decidir y que no queda durante el pago o después de comer.
4. Si no gira o se ve mal, ejecuta `ofbdine dump` en restaurante o `ofbtest dump` en tienda y utiliza `Recoger_diagnostico.cmd` de esta versión para adjuntar el diagnóstico. Una captura o vídeo permite evaluar brillo y movimiento; los logs por sí solos no prueban el renderizado.
