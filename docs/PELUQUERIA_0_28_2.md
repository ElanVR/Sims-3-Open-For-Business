# Peluquería: anclaje y reintentos — 0.28.2 candidata

## Desplazamiento de los Sims

El modelo, rig y rutas del sillón usan `COORDINATES(p - CENTER)`, con
`CENTER = (0.5, 0.5, 0)` en el original de TS2. La conversión corporal de la
0.28.0 escribía `COORDINATES(p)` y después restaba un origen de ruta que ya
tenía el centro descontado. El resultado añadía `(-0.5, 0, +0.5)` metros al
cliente y al estilista respecto al mueble: 0.707 metros en horizontal.

La corrección se deriva de ese centro y de las orientaciones de los RSLT
empaquetados. Modifica solamente la posición de `b__ROOT_bind__` en los veinte
CLIP corporales de adultos y niños. Los demás bytes de esos recursos se
conservan: manos, rotaciones, tiempos, eventos y todas las demás pistas.

No se desplaza ni gira el Sim desde C# para compensarlo. El modelo, rig, rutas,
animación del sillón y los puentes de postura conservan su contrato anterior.
La auditoría nativa confirma que los puentes no añaden otro origen espacial.

## Servicio que volvía a empezar

Una fase fallida, una selección de apariencia cancelada o una cola rechazada
dejaban la visita incompleta y disponible después de liberar el sillón. El
despachador autónomo volvía a solicitar el mismo servicio diez minutos de
simulación después, sin límite. La reproducción de la 0.28.1 repite ocho
intentos completos ante una selección de apariencia rechazada.

Ahora ese intento consume la actividad de estilismo de la visita y elimina la
actividad pendiente. El despachador no lo vuelve a encolar automáticamente ni
prueba otra silla en la misma solicitud. El cliente puede elegir otro servicio
disponible o volver a pedir explícitamente un cambio de imagen. El fallo no
marca el recibo como pagado, no cobra y no cambia la fidelidad.

Si el cliente autónomo ya no tiene otro servicio disponible en una peluquería,
el siguiente turno del despachador finaliza su visita por la salida habitual.
No queda retenido hasta el límite general de tres horas. Esta salida conserva
la libertad de los Sims controlables y las actividades de tiendas, restaurantes
y negocios con entrada vigente.

La descarga del mundo, el cambio de generación y la retirada del mod conservan
la recuperación de trabajo pendiente; no consumen el intento como si hubiera
fallado durante la partida. Los registros de liberación incluyen silla,
cliente, estilista, fase, liquidación y la decisión de impedir el reintento,
con guardias para Sims cuya descripción ya se haya retirado durante el cierre.

Los ciclos de trabajo previstos por las insignias siguen siendo los originales:
cinco sin insignia, cuatro con bronce, tres con plata y dos con oro. El grafo
contiene clips finitos; su arista `Loop -> Loop` requiere una petición explícita.

## Evidencia y alcance

Etapa: `D:/TS3_Modding_Build/OFB/salon_alignment_0_28_2`.

- `baseline/`: paquete y fuentes 0.28.1 preservados.
- `original_logs/` y `reported_alignment.png`: evidencia disponible del usuario.
- `animations/manifest.json`: veinte reemplazos, con TGI y SHA-256.
- `alignment_verification.json`: 43266 comprobaciones sobre 4086 cuadros;
  control negativo que detecta el sesgo anterior en todos ellos. Error máximo
  corregido de 2.71 mm, incluida la compresión original de los CLIP. El asiento
  animado del sillón también se contrasta con CRES/ANIM originales.
- `salon_retry_verification.json`: 875 comprobaciones de peluquería, 80 del
  despachador y cuatro
  controles negativos, con escenarios de fallos, cancelación, varias sillas,
  reintento manual, recibos, negocios mixtos y cierre.
- `native_audit.json` y `salon_runtime_independent_review.json`: contratos nativos
  de actores, puentes, sincronización y grafos, y revisión independiente.

Los registros disponibles solo conservaban actividad de restaurante. No
identifican el primer fallo nativo que disparó el reinicio de peluquería. La
reproducción demuestra el bucle de reintentos de la lógica gestionada.

El gate ejecuta además las 59 suites anteriores. El paquete conserva sus 4092
recursos: cambia la DLL y veinte CLIP; los otros 4071 son idénticos a la 0.28.1.
La marca de persistencia añadida en la 0.28.1 y su recuperación de negocios se
conservan. No se modifican partidas ni sus copias de seguridad.

Las comprobaciones de recursos y ejecución simulada no ejecutan el render, CAS,
las rutas ni la sincronización del motor. Falta observar dentro de TS3 un
servicio completo, la cancelación del editor y un reintento manual.
