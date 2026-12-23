# Restaurante como visitante — paridad TS2 0.36.3

Actualización sobre la 0.36.2 exacta. Implementa la auditoría `docs/RESTAURANTE_DIFERENCIAS_0_36_2.md` (A1–D1) cuando la unidad doméstica activa visita un restaurante que no le pertenece, conservando los flujos de propietario y NPC.

**Estado:** compilada, empaquetada e instalada (2026-12-01). SHA256 `9497f0bdee3ed85ff97fd42b31f7264e7facfe7b23fd48b52b77e2bb43c216f3`, 8175 recursos (1112 añadidos; los 7063 anteriores idénticos byte a byte salvo DLL y 23 STBL principales). Respaldo: 0.36.2. Las pruebas no ejecutan TS3: menús radiales, rutas, escenas SACS, render de accesorios y guardado requieren tu validación en el juego.

## Matriz de la auditoría

| ID | Implementado en 0.36.3 | Original |
| --- | --- | --- |
| A1 | Recuperar/cargar no vuelve a sentar al visitante que canceló; conserva estados 5/99 y etapas en curso | 7FDFFE55:2042; 7F4178FD:1013 |
| A2 | «Elección del chef» disponible sin elegir platos; los que falten se eligen automáticamente | 7FE2EAAA:1002/1003 |
| A3 | Carta de negocios con dueño filtrada por la habilidad media de los cocineros asignados (incluido el dueño en puesto de Chef) | AllowFoodTest; 101C |
| A4 | Público sin dueño: tarifa fija original; negocio de otra unidad doméstica conserva el porcentaje | 7F38AAD5:1007/1020 |
| A5 | El descuento por amistad depende del recepcionista del podio, no del dueño | 7FD46CD0:0484 |
| B1 | Sólo el líder pasa por recepción | 7FDFFE55:2004/2016 |
| B2 | Espera finita de recepción | 7FDFFE55:2004 |
| B3 | La actividad de mesa sigue sentada en estado 5 hasta pagar o cancelar; tras comer/beber se restaura la espera | 7FDFFE55:2017/205C |
| B4 | Pago manual y cupón no generan propina automática; «Dar propina» manual 1/5/10/25/100 | Person 212F/2130; NPC-Tip 1005 |
| B5 | Pagar en el podio termina la comida; lo no servido se cancela sin cobrar | 0452/2042 |
| B6 | Cocina: simmer-start, N ciclos aleatorios (season/stir/taste) con N = BCON[10,7,3,1] por nivel de Cocina, simmer-stop, y después la escena de emplatado aceptada | 7F2B8FB4:1007/1015; Stove_Globals 201D; BCON 1000 |
| B7 | Sólo el recepcionista intercepta a quien se va sin pagar | 7FC2FFB7:1000 |
| C1 | Clientes AUTO: cierre del negocio y 100 ciclos reales de espera completados (uno por ciclo pequeño terminado) | 2070/2072 |
| C2 | Espera original: primera lectura forzada; tirada 0–45 charla, 46–90 vaso, 91–99 lectura (máximo 3 lecturas por comida); carta 1/1/2/3 bucles, desvanecer y pullout al revés; vaso breathe 50 %/loop01 25 %/loop02 25 % que se conserva en la mano entre sorbos | 7FDFFE55:206C/2037/2057/207B |
| C3 | Precio mostrado = precio cobrado | 7F1F9E13:1007/1020 |
| D1 | Subcola de sociales de mesa con gestos y accesorios originales (ver abajo) | 7F1FCAC0, 7FECE1E3 |

## D1: sociales de mesa

| Social (texto original) | Aceptación | Efectos | Accesorios |
| --- | --- | --- | --- |
| Besar…/Soplar beso | regla nativa TS3 (Blow Kiss) | nativos TS3 | — |
| Irritar…/Arrojar la bebida | sin rechazo (original) | Social 4/−10; relación −13,5 una vez | vaso `barTumbler` |
| Coquetear…/Dar un bocadito | regla nativa «Flirt» | Social 10/8 (rechazo −6/0); relación 8,5 (−8) | tenedor o cuchara según el plato |
| Jugar…/Robar un bocadito | árbol 1031 con relación TS3, ánimo y Pulcritud | Social 4/3 (rechazo 4/0); relación 3 (−3,5) | tenedor/cuchara con su pose original |
| Proponer…/Compromiso por sorpresa | regla nativa TS3 (Propose Marriage), compromiso/rechazo/celos nativos | nativos | estuche (mano, mesa, receptor) y anillo |
| Coquetear…/Acariciar manos | regla nativa TS3 (Hold Hands) | nativos | — (inicio, 4 bucles sin repetir, final) |
| Entretener…/Brindar | árbol 1028 con relación, ánimo y Amabilidad | 1016/1017 y observadores | copas `toastFlute` para todos |
| Jugar…/Arrojar la comida | árbol 1048 (Pulcritud invertida) | Social 5/4 (rechazo 4/0); relación 7 (−7) | — |
| Acurrucarse / Charla amorosa / Besuqueo ardiente | Cuddle / Whisper in Ear / Make Out nativos | nativos | — |

- Posiciones de 7F1FCAC0:1023: frente (dirección 0), diagonal 45° (1/7) y lado (2/6). Izquierda (6/7) usa la misma animación reflejada: se refleja la pose original en espacio mundo con compensación de la pose de enlace y lados L/R intercambiados; los accesorios pasan a la otra mano.
- Barra: variantes «-bar» originales; no existe «frente» en barra (no se ofrece).
- Niños: sólo «Arrojar la comida» tiene originales infantiles (a2c/c2a/c2c).
- Reservados: adaptación aprobada a asientos dobles TS3; se ofrecen sólo cuando ambos comensales comparten el mismo objeto de asiento, lado a lado.
- El social se encola y se ejecuta dentro de la espera persistente de los participantes: el receptor suspende carta/vaso, nadie se levanta, Eat/Water no se encolan mientras participa y el plato real se conserva. Efectos una sola vez tras confirmar la escena.
- Relación compartida TS3: STR+LTR de cada dirección sumados, promediados y aplicados una vez; Social individual con los números originales.

## Adaptaciones y límites

- **Efectos visuales TS2** (`r_EP2_throwDrinkFx`, `r_EP2_foodFight*`) no existen en TS3; no se sustituyen. La bebida y la comida lanzadas se ven sólo por el gesto.
- **Hambre de «Dar un bocadito»**: el original la aplica desde el evento de mordisco del objeto comida; su valor no se ha leído aún del primario y no se inventa. Pendiente.
- **Pose mantenida de «Acariciar manos»** (1041/1042) durante otras acciones de la mesa: no portada; el social termina con su animación de cierre.
- **Autonomía NPC de sociales de mesa**: sólo dirigidos por el jugador.
- La orientación de accesorios en escenas reflejadas usa la pose original en la otra mano (sin reflejar la geometría del accesorio).
- Duraciones: los tiempos de TS2 y TS3 no se equiparan.

## Pruebas

- Dinero/carta/cupón 0.36.3: 48 + 40 comprobaciones de producción; 3 controles con código 0.36.2 rechazados.
- Coordinador: 431 comprobaciones; asientos: 6 controles negativos rechazados.
- Espera y cocina: 22 comprobaciones; 5 mutantes rechazados.
- Sociales de mesa: 25 comprobaciones; 9 mutantes rechazados; inventario de grafos.
- Regresión completa: 59 suites PASS. Fronteras ampliadas sólo con las APIs nuevas; la prueba de propinas pasa a la semántica original (fallo por falta de fondos definitivo, efectos una vez).
- Recursos D1: 229 grafos, 771 clips; 4172 bloques JAZZ validados con lector s3pi independiente; inventario 197/197.

## Recursos

Paquete completo único sobre la 0.36.2 exacta: DLL + 23 STBL principales; recursos privados nuevos (`local_ts3_restaurant_parity_0363`, `local_ts3_dining_socials_0363`). Todos los recursos anteriores quedan idénticos byte a byte.

## Dudas primarias no resueltas (sin cambios de comportamiento)

- Retirada por 240 minutos ligada a My003E, multa de 200 al ser capturado, comprobación «todos sentados» antes de servir y calidad Neutral de recetas: se conservan como en 0.36.2 hasta trazar el primario completo.

## Revisión de animaciones 0.36.4

Renders de diagnóstico desde los CLIP/JAZZ empaquetados (rig TS3 y mallas reales; no son capturas del juego): `tools/preview_dining_socials_0363.py`, GIFs en `build/previews_0363/` y en la carpeta de entrega `previews/`.

Defectos encontrados y corregidos (sólo recursos; mismo código y textos):

1. **Brazos en pose de enlace en todos los sociales.** Las ANIM de 7F1FCAC0/7FECE1E3 no traen FK de brazos: los mueven metas IK de manos en el modelo, en el propio cuerpo (muslos, columna, boca) y en el cuerpo del compañero (hombro, cadera, boca, mano). Ahora se resuelven las tres; las del compañero con su ANIM original colocada como en TS2 (frente a 2 casillas, diagonal 45° y lado a 1).
2. **Piernas/pelvis de pie.** Los sociales son capas de torso sobre la postura sentada; se compone el idle sentado original (`a2o-chairDining-idle-breathe`, `a2o/c2o-barstool-idle-breathe`; niño en mesa `c2o-chairLiving-idle-sitFwd-breath`, porque TS2 no tiene idle infantil de comedor) para pelvis/raíz e IK de pies ausentes.
3. **Estuche sobre la mesa** del compromiso exportado con ejes de accesorio de mano: ahora con la conversión de escena TS2→TS3 (0,80 m, delante de quien propone).
4. **Niños hundidos 14 cm** en «Arrojar la comida» a2c/c2a (archivos con raíz adulta): raíz, pelvis y pies del mismo social c2c; altura sentada 0,603 m (mesa) y 0,833 m (barra), igual que los clips infantiles aceptados.
5. Colisión de nombres de clips a2a/a2c/c2a/c2c y verificación de que ningún clip queda sobrescrito.

Revisados sin defectos: carta (1–3 bucles y guardado invertido), vaso (breathe/sorbos), cocción (olla, cuchara, sal, prueba), arrojar bebida, brindis con copas, acurrucarse.

Límite: la distancia real entre asientos TS3 no se conoce fuera del juego; el contacto (tenedor-boca, manos) usa la distancia TS2 y debe verificarse en partida.

Paquete 0.36.4: SHA256 `1ed79cde7579dd00820622c9d8e0b84ef0ed29ea1c50697f1b3b09072227e344`, 8175 recursos, instalado 2026-12-01 sobre la 0.36.3 (respaldo).
