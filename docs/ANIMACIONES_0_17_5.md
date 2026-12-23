# Candidata 0.17.5: transiciones y postura del mesero

Esta candidata conserva la corrección de elección de plato de 0.17.4.

## Qué encontré

El usuario observa T poses intermitentes, principalmente en el mesero. No se
reprodujo el defecto dentro de TS3 durante este trabajo. La revisión encontró
intervalos en los que se libera un controlador antes de preparar el siguiente:
el de llevar la bandeja se destruía antes de adquirir la escena y crear los
accesorios de servir. Esas operaciones pueden suspender la tarea. La carta,
además, terminaba con Reset/Dispose sin pedir su estado Exit normal.

Los extremos de las dos animaciones de tomar pedido no contienen una T pose:
sus brazos están a unos 18 grados de la vertical. Esto apunta a revisar la
transición entre controladores; no demuestra por sí solo la causa de todas las
T poses vistas en el juego.

## Cambios

- Las escenas de restaurante que terminan de pie entregan su salida al
  controlador nativo de postura usando BridgeOrigin, antes de destruirlas.
  Es el mecanismo que consume StandingPosture.Idle de TS3.
- La carta pide Exit después de End. No se vuelve a abrir el selector ni se
  descarta la elección persistida de 0.17.4.
- El mesero conserva la pose de bandeja mientras carga la escena de servir y
  prepara sus accesorios. La libera inmediatamente antes de solicitar Start.
- Las fases finitas de cincuenta y un grafos de restaurante, tienda y ropa usan
  mezcla explícita entre poses: máximo ocho fotogramas, aproximadamente 0.27 s.
  En gestos cortos se limita a un tercio de su duración por cada fundido.
- Se registra ANIM_HANDOFF_BEGIN/END para identificar cambios de controlador.

Los CLIP y sus eventos conservan exactamente sus bytes, velocidad y duración.
No se reducen arbitrariamente las rotaciones de brazos o manos: eso movería
los agarres. Se preservan los modelos, las ranuras, las máscaras y los
controladores persistentes de bolsa/ropa/bandeja. Los clientes sentados
conservan su postura; no se les fuerza a ponerse de pie.

## Comprobación local y límite

Veintiuna suites específicas cubren los wrappers de producción, regreso a
postura, cancelación/cambio de mundo, carta, pedidos repetidos, entrega de
bandeja, cocina/agua, elección de plato, caja, bolsa y ropa. Se comprueban
cincuenta y un JAZZ con un lector independiente s3pi y un delta binario que sólo
permite cambiar mezcla. Los dobles del motor no renderizan animaciones.

La apariencia y la desaparición de la T pose siguen pendientes de prueba real
en TS3. Esta candidata no se presenta como un port 1:1 certificado.

## Prueba en TS3

1. Inicia TS3 después de instalar la candidata; no hace falta recolocar objetos.
2. Abre un restaurante y observa varias vueltas del mesero: tomar pedido,
   recoger bandeja, caminar, servir y regresar a su posición normal.
3. Comprueba también abrir/cerrar la carta y terminar de beber/comer. Para la
   tienda, una compra y una reposición; para ropa, probarse un atuendo.
4. Para registrar el restaurante: Ctrl+Mayús+C, `ofbdine start 3`, Enter, cierra
   la consola y deja correr el juego. Tras reproducirlo: `ofbdine dump`.
5. Si persiste, indica qué estaba haciendo el mesero y si fue antes o después
   de animarse. Un vídeo corto permite evaluar la mezcla visual. Ejecuta
   Recoger_diagnostico.cmd para crear el ZIP en
   `D:\TS3_Modding_Diagnostics\animations_0_17_5`.

No se controla el juego ni se modifican partidas para estas comprobaciones.
