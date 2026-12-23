# Servo: composición del color y puntos de apoyo de las manos, 0.35.7

La captura del usuario rechaza el resultado visual de 0.35.6: cuerpo blanqueado respecto a la cabeza y manos juntas delante de la pelvis, incluso durante movimientos nativos. Los clips de TS2 porteados se ven bien. Los ensayos de skinning y las proyecciones FK anteriores no ejecutaban la composición de color ni el solucionador IK del motor.

## Color

Se extrajeron los compositores nativos `CasRgbaMask` (`0333406C:00000000:E37696463F6B2D6E`) y `HairUniversal` (`0333406C:00000000:70F0C0F9CB4A79E0`) en la etapa versionada `D:/TS3_Modding_Build/OFB/servo_compositor_0_35_7/research/`.

El cuerpo usa CasRgbaMask. Después de Overlay, DrawImage aplica Multiplier con `srcBlend="DestColor"` y `dstBlend="SrcColor"`: ambos términos suman `2 × Overlay × Multiplier`. Un multiplicador blanco duplica y satura la textura original. La cabeza usa otra receta; cambiar de forma arbitraria el brillo de ambas piezas habría ocultado esta diferencia.

Se añade una textura privada de 16×16, RGBA(128,128,128,255), con cinco mipmaps y formato DDS sin compresión. Solo el parámetro Multiplier de los dos CASP corporales cambia a esta textura. La ecuación vuelve a conservar la entrada con un error máximo de un nivel entre 256. No se alteran los RGB originales, especulares, normales, shaders ni los recursos de la cabeza. No se modifica el compositor global.

## Manos y brazos

El exportador había vaciado los índices BOND del CASP para evitar modificadores de silueta. El BOND normal nativo también contiene los desplazamientos de los puntos de contacto corporales. No es el BONE que controla la piel.

En el rig humano, los puntos `b__L_ThighTarget_slot` y `b__R_ThighTarget_slot` sin ese BOND coinciden en el centro de la pelvis. Los tres clips nativos `a_idle_neutral_loop_1/2/3` incluyen referencias IK a ellos. Las proyecciones FK no aplicaban esos objetivos; los clips TS2 horneados tampoco dependen de ellos de la misma manera. La coincidencia explica el síntoma de ambas manos agrupadas en la cadera y la diferencia entre los clips nativos y porteados; el resultado dibujado aún necesita confirmación en TS3.

Se restaura una copia privada del BOND normal de `amBodyEP2FrankenSim`, extraído de `The Sims 3 Ambitions/GameData/Shared/Packages/FullBuild_p04.package`, recurso `0355E0A6:18000001:00000000624E6BA5`. Sus 84 entradas son puntos `_slot`, con escala y rotación neutras. El payload se conserva byte por byte; solo se cambia la clave de raíz RCOL para no sobrescribir recursos del juego. Los objetivos de los muslos quedan separados 0.385468 m, fuera del radio de la pelvis de Servo (aproximadamente 0.128 m).

Las cinco referencias BOND del cuerpo apuntan al mismo perfil normal fijo, sin introducir morphs de gordura, musculatura u otros cambios en la silueta. Esto no cambia la identidad, las necesidades ni las animaciones de Servo y no lo convierte en SimBot. Los GEOM, el BONE humano privado de 121 huesos y los 527 clips de talleres permanecen idénticos a 0.35.6.

La revisión de apariencia 5 renueva una vez los atuendos ya guardados para aplicar ambos cambios a Servo existentes. Se conserva la recuperación y reversión ante interrupciones.

## Verificación y entrega

- `tools/build_servo_compositor_0357.py` genera dos CASP y añade dos recursos privados: IMG y BOND. No regenera modelos o clips.
- `tools/verify_servo_compositor_0357.py` vuelve a leer los CASP mediante el lector nativo de formatos, comprueba los mipmaps, reproduce la operación de mezcla nativa, compara el payload BOND completo y contrasta los objetivos IK con el rig y los clips originales. Rechaza explícitamente el multiplicador blanco y el CASP sin BOND anteriores: 228 comprobaciones.
- `tools/verify_servo_appearance_0353.py` ejecuta 17 comprobaciones del controlador real de recuperación, creación, interrupción y reversión, con las fronteras CAS del motor simuladas.
- Se exige compilación y regresión de las 59 suites sobre fuentes congeladas antes de empaquetar. `tools/package_servo_compositor_0357.py` verifica esas pruebas y relee el paquete completo: 6989 recursos, 3 reemplazos (dos CASP y DLL), 2 adiciones y 6984 recursos previos idénticos.
- No se añaden textos visibles ni se modifican las tablas de los 23 idiomas.

La instalación reemplaza el único package completo y requiere TS3 cerrado. Las cachés de composición anteriores se conservan aparte para que el juego regenere las del nuevo traje. No se modifican partidas. Los resultados y hashes finales están en los manifiestos de la etapa y de `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.7/`.

Las pruebas de recursos y del controlador no ejecutan el renderizador ni la mezcla IK nativos. La comprobación visual pendiente consiste en comparar cabeza y cuerpo bajo la misma iluminación y observar las manos de un Servo existente quieto, caminando y actuando, además de los clips TS2 ya aceptados. No se presenta la candidata como visualmente confirmada.
