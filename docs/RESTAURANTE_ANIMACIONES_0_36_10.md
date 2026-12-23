# Restaurante: mano del podio sin giro, chef de pie al remover y escenas sentadas sin T-pose — 0.36.10

Actualización sobre la 0.36.9 exacta. Sale del vídeo `2026-12-02 00-16-29.mkv` y de la foto del podio, revisados cuadro a cuadro. Cambian la DLL (versión 0.36.10.0) y 9 CLIP; el resto del paquete es idéntico byte a byte.

## 1. Mano que da una vuelta completa (foto del podio y otros 3 clips)

**Qué se ve:** al tomar la carta en el podio, la mano derecha se dobla y se voltea en unos pocos cuadros, y luego se queda en esa postura.

**Causa:** en `podium_browse_menu_general_begin` (adulto y niño), la mano derecha recorre unos 290° en 10 cuadros (17–27) para llegar a una orientación que está a solo 72°. Es decir, da la vuelta por el camino largo. La fuente de TS2 nunca gira la mano más de 4° por cuadro.

**Detección:** `tools/fix_rotation_spins_0370.py` busca giros que siguen siempre en el mismo sentido, sumando el vector de rotación de cada cuadro. Un giro así es mucho mayor que la rotación directa entre sus extremos. Los gestos de ida y vuelta se cancelan en esa suma y no se tocan. En los 50 clips aparecen 4:

| Clip | Hueso | Cuadros | Antes → después |
|---|---|---|---|
| a_/c_ podium_browse_menu_general_begin | mano derecha | 17–27 | 290° → 72° |
| servingTray_serveFood_upScale | mano izquierda | 90–106 | 313° → 65° |
| industrialStove_cook_version3 | antebrazo y mano izquierdos | 162–178 | 310° → 43–46° |

**Corrección:** solo esa ventana se sustituye por el camino corto entre sus extremos, con interpolación suavizada. Los demás huesos, cuadros, eventos y el actor no cambian.

**Verificación:**
- Las posiciones de las manos no cambian.
- La flexión de la muñeca no supera la del clip antiguo.
- El agarre de la sartén en cocinar v3 no cambia: mediana 1,5 cm y p95 25,5 cm, antes y después.
- En el inicio de la carta ya no hay saltos de más de 30° por cuadro.
- Render con malla de TS3: `previews/carta_podio_mano_0370.png`.

**Lo que no se cambió:** la flexión que se mantiene mientras el Sim sujeta la carta (unos 70°) es la del original de TS2, con el mismo tamaño y sentido. No es un error de conversión.

## 2. Chef removiendo la olla con las rodillas dentro de la cocina

**Qué se ve en el vídeo (196–214 s):** mientras remueve la olla, el chef dobla las dos rodillas hacia delante y se mete en el mueble de la cocina. Parece agachado y con las piernas torcidas.

**Causa:**
- Estos 5 clips (`stove_simmer` start, loopSeason, loopStir, loopTaste y stop, de la 0.36.3) nunca pasaron por la reconversión suave de la 0.36.7: esa tanda no incluía su carpeta. Conservaban el exportador antiguo, con su vibración.
- El original de TS2 mantiene las rodillas dobladas unos 43° y la pelvis 6 cm más baja, para apoyarse en la encimera, que en TS2 es menos profunda. La cocina de TS3 sobresale más, así que esa flexión mete las rodillas en el mueble.

**Corrección:**
1. Reconversión con el mismo conversor que los demás clips del restaurante.
2. Orientación de las manos del clip antiguo, la herramienta de la 0.36.9.
3. `tools/straighten_simmer_legs_0370.py`: sube la pelvis solo lo necesario (3–6 cm) para que las piernas lleguen casi rectas a los pies, que no se mueven. Después recalcula cada pierna sobre su pie y cada brazo sobre su mano. La mano, la cuchara y la olla quedan donde estaban, con menos de 1 mm de diferencia.

**Verificación:**
- Rodillas: de 31–46° a 11–21°. Ahora quedan unos 7 cm más atrás, por detrás de la punta de los pies.
- Vibración (sacudida p95): de 10,6–26,5 mm a 2,8–8,0 mm.
- Sin giros largos.
- Render con malla: `previews/simmer_legs_fix_0370.png`.
- Única excepción: en el primer cuadro de start y el último de stop, el brazo cuelga estirado y la mano queda 2,7 cm más alta. No sujeta nada en esos cuadros.

**Pendiente de revisar:** en cocinar v1–v3, al tapar el plato, la campana pasa por delante del cuerpo. Las piernas y el agarre de la sartén están bien. Falta compararlo con el original.

## 3. Saltos y T-pose del cliente sentado

**Qué se ve en el vídeo:**
- A los 68,6 s, el cliente sentado salta de golpe de pose, en un solo cuadro, mientras está en la fase del vaso de agua.
- Entre los 72,8 y los 74,0 s queda en la pose de referencia: brazos en cruz, la T-pose.

**Descartado:**
- Los datos de los clips: no hay pistas vacías ni cuadros nulos.
- Las referencias de los grafos: todos los clips que nombran los grafos instalados existen en el paquete.

**Causa probable (en el código):** cuando una escena sentada deja de estar vigente a mitad, su controlador se reiniciaba en pleno clip, sin pasar por `End` ni `Exit`. Esto pasa con la comida que llega, con una acción con un empleado que libera la espera, o con una interrupción. Esta es la parte de beber, guardar el vaso y leer la carta. Ese reinicio produce exactamente un salto instantáneo y deja al Sim sin animación propia hasta que su postura vuelve a tomar el control.

**Correcciones:**
- **Cierre ordenado de las escenas sentadas.** Si beber, la carta o el vaso se interrumpen y el Sim sigue sentado, primero termina el clip finito de guardar (`End`) y luego `Exit`. Ya no se corta a mitad. Afecta a `RestaurantScene.Seated`, `ReadMenu`, `Sip` y `PutGlassDown`. Traza: `SEATED_GRACEFUL_END`.
- **Ningún Sim sentado entra en escenas de pie.** El saludo con apretón de manos, la reprimenda, la propina y las escenas sociales originales de pie (`OriginalBusinessSocial`) ya no toman a un Sim sentado. `RestaurantPeers` tampoco lanza el saludo ni la captura contra un cliente sentado, así que ya no libera su espera de mesa por ello. Trazas: `STANDING_SCENE_SKIPPED_SEATED`, `ORIGINAL_SOCIAL_SKIPPED_SEATED` y `PEER_SKIPPED_SEATED_RECEIVER`.
- **Diagnóstico.** Si una escena se descarta sin haber pedido `Exit`, se registra `SCENE_RESET_BEFORE_EXIT` con el grafo, la postura y la fase del vaso.

**Límite:** la causa de la T-pose no está confirmada con un log: el vídeo no trae uno. Las correcciones cubren los caminos de código que pueden producirla y dejan trazas para confirmarlo. Antes de la próxima prueba, escribe `ofbdebug on` en la consola de trucos. Si vuelve a aparecer, el log `OFBDebug_Export_*.xml` dirá qué escena fue.

## Validación

- Compilación y las 59 baterías de regresión: PASS.
- Paquete completo único sobre la 0.36.9 exacta. Los 9 CLIP conservan instancia, eventos, actor y número de cuadros.
- Falta comprobarlo en el juego: la mano del podio, servir en alta gama, cocinar v3, el chef removiendo la olla y el cliente sentado durante el agua, la carta y la llegada de la comida.

## Entrega

Paquete completo único que reemplaza al anterior. Respaldo: 0.36.9. Instalar con TS3 cerrado.
