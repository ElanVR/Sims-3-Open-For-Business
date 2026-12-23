# Restaurante: animaciones antiguas sin vibración — 0.36.7

Actualización sobre la 0.36.6 exacta. Sustituye 47 clips corporales antiguos del restaurante, que vibraban y daban saltos entre fotogramas, por una reconversión fiel al original de TS2. Conserva las mismas instancias, eventos, actores y duraciones. La DLL, los grafos, los accesorios, los textos y el resto de recursos no cambian.

## Diagnóstico, fotograma a fotograma

`tools/measure_clip_jitter_0367.py` mide cada clip como lo muestrea el motor, en todos los fotogramas a 30 Hz, sobre manos, antebrazos, cabeza, pelvis y pies. `tools/measure_source_jitter_0367.py` mide lo mismo en la ANIM original de TS2. Lo que supera al original es vibración añadida por la conversión.

| Escena | Original TS2 | Instalado (0.36.6) | 0.36.7 |
| --- | --- | --- | --- |
| Bienvenida del recepcionista | 15,9 mm | 48,7 mm | 16,6 mm |
| Servir | 10,6 mm | 46,4 mm | 11,0 mm |
| Recoger la bandeja | 9,6 mm | 57,3 mm | 9,7 mm |
| Comensal de la bandeja | 24,2 mm | 74,6 mm | 18,9 mm |
| Tomar pedido (bajo) | — | 62,0 mm | 12,8 mm |
| Dejar el vaso | — | 83,8 mm | 3,7 mm |

(Sacudida de posición, percentil 95. La tabla completa por clip está en `local_ts3_restaurant_motion_0367/manifest.json`.)

**Causa.** El exportador antiguo resolvía la IK de cada fotograma por separado. Muñecas, antebrazos y rodillas saltaban entre soluciones vecinas (giros de 30 a 100° entre fotogramas) y los pies se deslizaban: 268–404 cm de recorrido en «cocinar», frente a 118–140 cm sin vibración. Las animaciones recientes, como Contratar, la reparación del servo, los sociales de mesa y el apretón, usan el conversor de escenas 0.34. Ese conversor reparte el giro de muñeca de forma continua y no tiene este problema.

## Corrección

- `tools/reconvert_restaurant_scenes_0367.py` reutiliza el conversor 0.34 aceptado con una corrección propia de estas fuentes. En las ANIM sentadas, varias metas IK de la mano comparten el controlador `r_handcontrol1_noxyzoffset` (boca, superficie del muslo, ojos). El conversor 0.34 lo enganchaba a un único hueso, el de la última meta. Por eso la mano que bebe acababa en el regazo y el comensal no se cubría al recibir la bandeja. Ahora cada meta tiene su propia copia del controlador, enganchada a su hueso.
- Los adultos sentados beben con la mano en la boca, igual que antes. Las manos en reposo quedan sobre los muslos; el clip antiguo las dejaba por debajo del asiento. El comensal de la bandeja se cubre la cara.
- **Se conservan:** las tres variantes de cocinar, porque solo el clip antiguo agarra el mango de la sartén con precisión (2 cm frente a 10–46 cm de las reconversiones), y la regañina fuerte (relleno de pose hasta 88 fotogramas, sin vibración añadida).

## Verificación

- Renders con mallas nativas de TS3 (cuerpo, zapatos y pelo de FullBuild0, más una cabeza simple) y accesorios reales: `tools/preview_restaurant_models_0367.py`, con el lector GEOM `tools/ts3_geom_reader.py`. Las comparaciones antes/después están en `previews/`. Los muebles son aproximados y los renders no son capturas del juego.
- El empaquetador exige, clip a clip, que eventos, actor y número de fotogramas sean iguales a los instalados, y que el recurso sustituido sea exactamente el de la 0.36.6.
- Sin cambios de código, así que la DLL es la misma de la 0.36.6 y siguen valiendo sus 59 suites.

## Registro de la 0.36.6 (sin cambios en esta versión)

- El saludo tardó 29 s en empezar tras la ruta y 23 s en terminar; el registro no tiene trazas suficientes para localizarlo.
- «Irse sin pagar»: la captura falló tres veces antes de lograrse.

Pendiente: medir los tiempos de cada paso.

## Entrega

Paquete completo único sobre la 0.36.6 exacta; 47 CLIP reemplazados. Respaldo: 0.36.6. Instalar con TS3 cerrado.

**Pendiente en el juego:** la fusión nativa entre clips y los contactos reales.
