# Restaurante: animaciones fluidas sin brazos retorcidos — 0.36.9

Actualización sobre la 0.36.8 exacta. Corrige la corrupción que se vio en el juego en las animaciones reconvertidas en 0.36.7/0.36.8 (cocinar, beber sentado, carta en el podio, carta sentado): antebrazos retorcidos con rayas en la piel y manos giradas. Sustituye los mismos 50 CLIP, con las mismas instancias, eventos, actor y fotogramas. La DLL no cambia.

## Causa

El reparto de torsión del conversor 0.34 llevaba los huesos auxiliares de muñeca (`b__L_Wrist__`, `b__R_Wrist__`) hasta 180° en estas ANIM de TS2. Los clips antiguos aceptados nunca animan esos huesos (0–2°). Esa torsión estira la piel del antebrazo, como un envoltorio de caramelo, y cambiaba la orientación de algunas manos: en cocinar v2/v3, hasta 176°.

## Corrección

`tools/restore_hand_orientation_0369.py`, fotograma a fotograma en el espacio de TS3:

- **Muñeca:** los huesos auxiliares vuelven al valor del clip antiguo.
- **Antebrazo:** recupera el giro del clip antiguo alrededor de su propio eje. Primero se quitan los picos con una mediana de 5 fotogramas y luego se suaviza; la dirección del antebrazo, el codo y la posición de la mano no cambian.
- **Mano:** recupera la orientación absoluta del clip antiguo, también sin picos y suavizada. Así los accesorios y los contactos se ven como antes. En tres clips (carta en barra, inicio y bucle, y el bucle del vaso infantil en barra) esa orientación doblaba la muñeca más que el clip antiguo, y se usa en su lugar la orientación de la mano relativa al antebrazo del antiguo.
- **Resto:** brazos, cuerpo, piernas y posiciones siguen la reconversión suave.

## Verificación (50 clips, todos correctos)

- Torsión de muñeca de 3° o menos.
- Ángulo mano-antebrazo (p95) dentro de +15° del clip antiguo.
- Posición de las manos idéntica a la del clip suave (menos de 2 mm).
- Vibración: mediana de la sacudida p95 de 24,2 mm (clips antiguos) a 7,9 mm.
- Agarre de la sartén al cocinar: v1 a 2,1 cm, v3 a 1,5 cm, como el clip antiguo.

El detalle por clip está en `local_ts3_restaurant_motion_0369/manifest.json`.

**Límite:** el render con mallas no muestra el estiramiento de la piel; la comprobación se hace sobre los huesos. Falta confirmarlo en el juego.

## Entrega

Paquete completo único sobre la 0.36.8 exacta. Respaldo: 0.36.8. Instalar con TS3 cerrado.
