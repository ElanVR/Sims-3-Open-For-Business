# Restaurante 0.36.14 — el chef cocina sin la pose en T

## Qué se corrige
En el banco de pruebas en el juego, con la cámara lateral sobre el chef (ejecución `20261202_121126`, 0.36.13), aparecían dos fallos:
- En las variantes 2 y 3 de cocinar, al tapar el plato, el chef abría los dos brazos en cruz durante ~2 s (pose en T).
- En otros tramos, el brazo derecho se quedaba rígido y separado del cuerpo.

Con 0.36.14 los dos brazos siguen en todo momento el recorrido de las manos de la conversión original aceptada: la sartén, la botella y la tapa.

![antes y después](../previews/cocinar_tpose_03614.png)

La imagen alterna filas de 0.36.13 (ejecución `20261202_121126`, franja oscura) y de 0.36.14 (ejecución `20261202_125402`, franja verde). Cada fila va de 1 s antes a 2,2 s después del evento 141 (tapar el plato), a 5 cuadros por segundo.
- **Antes:** los dos brazos en cruz.
- **Ahora:** el chef alcanza la campana, la sube junto al cuerpo y vuelve a la sartén.

## Causa
- Desde 0.36.8 las tres animaciones de cocinar (`a_elanvrOFB_industrialStove_cook_version1..3_x`) son la reconversión de 0.34.
- Esa reconversión coloca el fogón en reposo. Los objetivos de la mano derecha (botella y tapa) se mueven con la animación propia del fogón, así que quedaban fuera de alcance. En algunos cuadros el brazo se quedaba además en la pose de referencia de TS2, que es la T.
- 0.36.8 solo volvió a resolver el brazo **izquierdo**, y lo hizo con los pesos de contacto de la cadena **derecha**.
- Las animaciones heredadas (`local_ts3_restaurant_completion`) resuelven todos los objetivos sobre el fogón animado y nunca muestran la T, pero vibran.

## Cambio
`tools/rebuild_cook_arms_03614.py` vuelve a resolver **los dos brazos** de las tres animaciones instaladas, cuadro a cuadro:
- **Recorrido de la mano:** el de la animación heredada. Se suaviza con una mediana de 5 cuadros y un filtro gaussiano (σ 1,5), salvo mientras el ANIM original de TS2 declara el contacto de **esa** mano con el fogón. Durante ese contacto se usa el recorrido exacto, mezclado según el peso, para que el agarre quede donde estaba.
- **Orientación de la mano y codo:** también se suavizan.
- **Muñeca y antebrazo:** se restauran como en 0.36.9 (`restore_hand_orientation_0369.restore`).
- **Sin cambios:** cuerpo, piernas, clavículas, dedos, raíz, eventos, actor y número de cuadros.

Solo cambian las tres animaciones y la versión de la DLL en `Bootstrap.cs`; los demás recursos de 0.36.13 quedan idénticos byte a byte. Es un único `.package` completo, sin DLL en Overrides.

| Animación | Sacudida p95 antes → después | Agarre de la sartén, mediana (izquierda) |
|---|---|---|
| cocinar v1 | 46 → 34 mm | 2,3 cm |
| cocinar v2 | 57 → 50 mm | — |
| cocinar v3 | 51 → 50 mm | 1,5 cm |

En v2 no hay mediana de agarre útil: la métrica hereda el mismo cruce de cadenas que se corrigió aquí.

## Lo que no era un fallo
- **«Cocina como 3 veces».** El escenario `cook` del banco ejecuta a propósito las tres variantes seguidas (v1, v2, v3) para revisarlas. En el restaurante, cada mesa reproduce solo una, elegida al azar (`CookVariant`).
- **«Repite varias veces la misma animación».** Es el guiso (sazonar, remover, probar) antes de emplatar, y es fiel a TS2: la BHAV 1007 lo repite según la habilidad de cocina del chef.

  | Habilidad de cocina | Repeticiones |
  |---|---|
  | 0–3 | 10 (~42 s) |
  | 4–6 | 7 |
  | 7–9 | 3 |
  | 10 | 1 |

  Se puede acortar si se prefiere, pero sería una adaptación respecto a TS2.

## Límites conocidos
En v3, cuadros 143–148, el brazo derecho se estira hacia el fondo del fogón. En TS2 ese alcance ya mide 1,09 veces la longitud del brazo, y con el torso de TS3 la mano se queda hasta 20 cm corta del recorrido original. Se ve como un brazo extendido hacia el fogón, no como una T.

## Verificación
- 59 suites locales: PASS.
- El paquete conserva el contrato de eventos, actor y número de cuadros de cada animación.
- Banco de pruebas en TS3 sobre 0.36.14 instalada (`--scenarios prepare,cook2,cook3`, ejecución `20261202_125402`): PASS 3/3, sin excepciones.
  - No hay pose en T en v2 ni en v3.
  - El paso del guiso (10 repeticiones) a emplatar es limpio.
  - Producción restaurada y partida base intacta.
- Entre el final del guiso y el emplatado el chef se queda de pie ~2,5 s mientras se monta la segunda escena. Esa pausa ya existía y no forma parte de este cambio.

## Pendiente
Validarlo en un restaurante real, con clientes, mesas y personal asignado.

## Respaldo
Para volver atrás, usa 0.36.13: `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.36.13\Elanvr_OpenForBusiness_TS3.package`.
