# Corrección del letrero — 0.7.1

**8 de octubre de 2026 · Abren Negocios para TS3**

Las capturas del usuario de 0.7.0 mostraron tres defectos reales que las comprobaciones anteriores del paquete no detectaron: desaparición en Vivir, dibujo recortado y separación de la pared. Esta revisión corrige las causas identificadas. Falta su comprobación dentro del juego.

## Cambios

| Defecto | Causa identificada | Corrección |
|---|---|---|
| Desaparece al pasar a Vivir | La creación por OBJK usa VPXY, pero el cambio de modelo al actualizar el estado debe apuntar al render MODL. Se estaba pasando VPXY a `ObjectSetModel`. | El script usa `0x01661233` para el cambio de modelo. La creación conserva `0x736884F1`. |
| Textura recortada y franjas rojas en marco/cordón | Una UV original alcanzaba 1.000000357 por redondeo; el cálculo `ceil` duplicaba la escala del atlas a `2/32767`. | La escala conserva `1/32767` con tolerancia menor que un paso de cuantización. Se mantienen los píxeles DXT1 originales y las UV originales dentro de su precisión. |
| Flota delante de la pared | Se conservó la orientación genérica de un objeto de suelo y solo se añadió `OnWall`. Faltaba el borde de pared y la malla quedaba en Z positivo. | Rotación vertical de 180° sin invertir triángulos; el soporte se alinea con Z = −0.495. Se aplican los flags nativos de decoración mural `0xCC02` y colocación `None = 1`. |

El punto posterior del soporte queda a 5 mm del plano nativo de pared Z = −0.5 para evitar intersección visual. El panel mantiene la separación física de su soporte y cuerda. No se aplana la geometría.

Se contrastaron las flags con el objeto mural nativo `SculptureWallMountedFish` y los usos de claves MODL con los scripts locales de TS3. Para el empaquetado UV se consultó también la explicación original del autor de ObjectTool: [UV Scales again — Wes Howe](https://modthesims.info/showthread.php?t=372040).

## Qué probar

1. Cierra el juego para sustituir el paquete. El instalador conserva el paquete anterior y las cachés en el disco D.
2. Tras reiniciar, **vende y vuelve a comprar/colocar el letrero anterior** para aplicar las nuevas flags de pared.
3. Comprueba el marco de madera, la cuerda y el símbolo completo en modo Comprar.
4. Pasa a Vivir con las paredes levantadas. Comprueba que el objeto sigue visible y se puede pulsar.
5. Abre/cierra el negocio desde él; ambos estados deben mostrar símbolos completos.
6. Comprueba el anclaje lateralmente y guarda/carga con un negocio abierto.

Las identidades del catálogo, precio y acciones se conservan. Los 26 recursos de los carteles de agotado que ya funcionaban no se regeneraron con esta corrección.

## Verificación disponible

- Compilación con las bibliotecas de tu instalación de TS3.
- Pruebas del flujo y un contrato explícito que rechaza VPXY en el cambio de modelo en Vivir.
- Decodificación de UV, posiciones, normales y triángulos de MODL/MLOD.
- Comprobación específica de la escala `1/32767`, profundidad de pared y flags completas de colocación.
- Render externo texturizado a partir de las mallas convertidas: [vista previa](Vistas_previas/Letrero_abierto_cerrado.png). **No es una captura de TS3.**

Estos controles no certifican el comportamiento nativo de colocación, renderizado o guardado. La confirmación de esos puntos depende de la siguiente prueba del usuario.
