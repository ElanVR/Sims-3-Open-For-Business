# Ropa: continuidad de animaciones — candidata 0.26.8

## Evidencia del usuario

Vídeo `C:/Users/adaf2/Videos/2026-10-23 11-35-52.mkv`, 1920×1080,
30 fps, 82,933 s, grabado con la 0.26.7. La copia de registros, la extracción
a 30 fps y los contactos de 30 cuadros consecutivos están en
`D:/TS3_Modding_Build/OFB/clothing_choreography_0_26_8/`.

| Intervalo del vídeo | Problema observado | Cambio |
| --- | --- | --- |
| 14–18,5 s | Cambio de pose/posición de la prenda entre recogida y transporte | El prop conserva su calibración de mano al reiniciar el driver; se muestra desde un evento de su pose preparada. |
| 22,7–23,4 s | Partes animadas del vestidor vuelven al estado inicial tras entrar | `HoldAllPoses` en el grafo, como en `Eat` y `TattooChair` nativos; los objetos no funden hacia la pose de enlace. |
| 29,933 s, cuadro 898 | Aparición breve afuera, seguida de la salida desde el interior | El Sim permanece oculto hasta el cuadro 2 del clip real de salida. Se elimina el fundido espacial desde la raíz exterior de `Change`. |
| 31,933–32,133 s | Giro forzado y brazos en pose de enlace al terminar | El marco de salida se prepara mientras el Sim está oculto; el clip conserva la misma trayectoria mundial y termina ya orientado para el reposo. |
| 40–42 y 51,5–56,6 s | Saltos entre gestos del espejo y reposo | Se conserva la pose final durante las pausas; el puente al reposo se hace una sola vez al finalizar la escena. |
| 71,4–71,8 y 76,7–78,4 s | Giro y cambios del prop antes de devolverlo | La salida y la devolución usan la misma preparación oculta por eventos. |

Los registros de las 11:37 confirman la devolución completa sin consumir stock.
El error de NRaas.GoHere de las 11:40 corresponde a otro Sim, otra interacción
y otro solar; no se utiliza como explicación de los saltos del vídeo.

## Corrección

- 22 grafos privados de ropa conservan las poses finitas. Se mantienen sus
  actores, transiciones, prioridades, máscaras y nodos de parada explícitos.
  El grafo nativo de transporte y su máscara no se modifican.
- Se conserva el fundido de entrada anterior de los Sims, salvo la salida del
  vestidor: esta necesita empezar directamente en su pose interior, todavía
  oculta. Los objetos no interpolan su unión a la mano desde una identidad.
- Tres clips corporales `GetOut` cambian su raíz al marco exterior. El código
  gira el origen del actor **mientras está oculto**, antes de pedir la salida.
  Ambas transformaciones se cancelan en el mundo en todas sus muestras. No es
  otro giro de las mallas, rutas o animaciones completas del Sim.
- El evento privado 49001, a 2/30 s del clip, restaura la visibilidad desde la
  salida ya preparada. Se usa en prueba, cambio de ropa y salidas de pareja.
  Si falta el evento, la acción falla y la recuperación restaura al Sim.
- Los eventos 49002 preparan la visibilidad de la prenda en transporte y
  devolución. El transporte conserva la fábrica nativa, pero adquiere y retiene
  su driver antes de registrar el evento y entrar en `Carry`.
- El rig de la prenda conserva la pose de transporte calibrada también cuando
  se reinicia su driver. Sus mallas, materiales, texturas y pesos no cambian.
- Antes de entrar al vestidor se libera la máscara de brazo del transporte,
  conservando la prenda visible; la entrada controla ambos brazos.

## Alcance y verificación

Fuentes de producción: versión, `ClothingAnimationSession`,
`ClothingFittingJourney`, `ClothingWardrobe` y `ClothingBoothSocials`.
Se conservan el controlador 3D aceptado, la separación de planificar/cambiar,
las rutas y los 252 recursos de orientación de la 0.26.7, así como todos los
swatches, materiales, texturas y modelos de los muebles.

Los verificadores de esta candidata leen los recursos serializados, todas las
muestras de salida y los eventos. Las pruebas gestionadas cubren visibilidad
antes/después del marcador, dos modelos, dos edades, cuatro orientaciones,
cancelación, marcador ausente, recuperación, parejas, espejo y transporte.
El gate ejecuta también la comparación aislada de toldos 0.22.1/actual,
el flujo de armario adquirido y las 59 suites de regresión.

Estas comprobaciones no renderizan TS3. La fluidez visual de la candidata
requiere otra prueba del usuario; no se presenta el vídeo anterior como una
validación del paquete nuevo.

## Herramientas y reproducción

`tools/build_clothing_choreography_0268.py` aplica exclusivamente este overlay
a la copia inmutable de la 0.26.7; no ejecuta exportadores históricos sobre sus
resultados. `verify_clothing_choreography_0268.py` y
`gate_clothing_choreography_0268.py` comprueban sus recursos y fuentes.
Los exportadores históricos siguen siendo procedencia de los clips, no el
paquete activo. Las futuras exportaciones deben conservar este contrato de
pose, visibilidad y marco de salida mediante su fase final de coreografía.
