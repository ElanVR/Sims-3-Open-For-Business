# Restaurante: cocinar y recoger la bandeja sin vibración — 0.36.8

Actualización sobre la 0.36.7 exacta. Quita la vibración de las tres variantes de cocinar y de recoger la bandeja. Conserva el contacto de la mano izquierda con el mango de la sartén y con el asa de la bandeja. Sustituye 4 CLIP con las mismas instancias, eventos, actor y fotogramas. La DLL y el resto de recursos no cambian.

## Problema

En la 0.36.7 cocinar seguía con el clip antiguo: era el único que agarraba el mango de la sartén, que mueve la animación de la propia cocina. Pero vibraba: triplicaba la sacudida del original y movía el codo hasta 105–161° entre fotogramas.

Lo que se probó y se midió:
- Leer la meta en espacio de modelo: la mano queda a 46 cm.
- Conservar la FK original: 55 cm.
- Usar la cocina como compañero en el conversor 0.34: 10 cm.
- Sustituir solo el brazo por el del exportador antiguo: vuelve la vibración.

## Corrección

`tools/fix_cook_contact_0367.py` trabaja en el espacio de TS3, sobre clips terminados:

1. Parte de la reconversión corregida, que no vibra.
2. En los fotogramas en que la ANIM original declara el contacto con el objeto (peso tipo 2), vuelve a resolver solo el brazo izquierdo. La mano va a la posición y orientación del clip antiguo, que ya está sobre el mango, y el polo es el codo del clip suave.
3. Fuera del contacto el brazo queda como en el clip suave; las dos fases se mezclan con el peso de contacto del original.

## Resultado medido

| Clip | Sacudida p95 (original / 0.36.7 / 0.36.8) | Agarre en contacto (0.36.7 → 0.36.8) |
| --- | --- | --- |
| Cocinar v1 | 37,9 / 111,4 / 45,9 mm | mediana 2,0 → 2,2 cm; p95 7,7 → 7,2 cm |
| Cocinar v2 | 40,0 / 103,1 / 57,4 mm | igual que el instalado |
| Cocinar v3 | 51,0 / 139,6 / 51,2 mm | mediana 1,5 → 1,5 cm |
| Recoger la bandeja | 9,6 / 9,7 (mano a 8,5 cm del asa del antiguo) / 15,0 mm | mano sobre el recorrido del antiguo: mediana 0, p95 4,4 cm |

El giro máximo del codo entre fotogramas en cocinar baja de 105–161° a 53–64°.

## Verificación

- `tools/measure_cook_contact_0367.py` mide el agarre en el espacio de TS3: la mano con su slot y BOND, frente a `slot_fry1_ik_surface` de la cocina en su ruta, posada por el CLIP de la cocina.
- `tools/measure_clip_jitter_0367.py` y `tools/measure_source_jitter_0367.py` miden el temblor de cada clip y del original.
- Renders con mallas TS3, fotograma a fotograma: `previews/cocinar_fotograma_a_fotograma_antes_despues.gif`.
- El empaquetador exige eventos, actor y fotogramas iguales a los de la 0.36.7, y que el recurso sustituido sea el instalado.

## Entrega

Paquete completo único sobre la 0.36.7 exacta. Respaldo: 0.36.7. Instalar con TS3 cerrado.

**Pendiente en el juego:** el contacto real con la sartén y la bandeja, y la fusión nativa entre clips.
