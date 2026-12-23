# Restaurante 0.17.2 — cocina, agua y contacto con accesorios

## Evidencia de 0.17.1

Diagnóstico: `D:\TS3_Modding_Diagnostics\restaurant_0_17_1\20261015_231745_464.zip`. La primera visita llegó a Eating con plato real servido, pero sin EatBegin; el comensal permaneció en la escena del agua. Otra visita repitió PrepareBatch con variante 1 y fallos Scene.Event.111: mano ocupada. El usuario mostró además la mano atravesando la tapa de la olla de la cocina, un objeto distinto de la campana de la bandeja.

El archivo de crash de las 22:50:22 incluido en ese ZIP es anterior a la instalación de 0.17.1, registrada a las 22:51:37. No se atribuye a esta prueba posterior.

## Cambios

- La variante 1 usa cuchara a la derecha y especiero a la izquierda, simultáneamente, tal como indican los eventos originales. Se exportó la pose original `o-industrialStove-spiceShaker-lh`; antes también se utilizaba una pose derecha en ese actor. Ese conflicto marcaba la preparación como fallida, ocultaba la bandeja y provocaba los reintentos.
- Las ocho escenas de carta/agua (adulto/niño, mesa/barra) tienen fases finitas. Antes los estados Loop1/Loop2 se exportaban como LoopAsNeeded/Looping y la petición bloqueante no devolvía el control al servicio.
- Si llega comida durante un sorbo, se termina ese sorbo y se ejecutan el stop y el evento original que retira el vaso; no se pide otro sorbo. Después puede ejecutarse el Eat nativo que estaba encolado. Una cancelación real o cambio de mundo sigue invalidando la escena.
- Los contactos con la cocina se retargetean al centro de agarre físico, compensando las proporciones de mano y la ranura CAS/BOND de TS3. Antes sólo se preservaba el origen de la muñeca. Se conservan los contactos animados de la cocina; no se gira toda la tapa ni se cambian los exportadores de tienda.
- Nuevas trazas `SEATED_WATER_BEGIN/END` y `SEATED_MENU_BEGIN/END` permiten comprobar la salida de cada escena.

## Verificación y límites

75 suites locales. La nueva prueba ejecuta la clase de escena de producción con los eventos ANIM originales de las tres variantes, comprueba ambas manos y reproduce el bloqueo de los ocho JAZZ anteriores. Cubre llegada de comida durante Loop1, omisión del siguiente sorbo, retirada del vaso, liberación de accesorios y cambios de mundo. El doble de máquina de estados comprueba el contrato de las fases; no ejecuta SACS ni simula TS3.

Otra prueba lee de vuelta los CLIP serializados y mide el contacto del agarre contra las curvas originales, comparándolo con 0.17.1. En la tapa de la variante 2 el error canónico queda por debajo de 2 mm. Algunos contactos del brazo derecho de la variante 3 exceden el alcance de los segmentos nativos; se mantiene su longitud y queda un residual máximo aproximado de 1,75 cm. Diferentes cuerpos CAS y el resultado visual aún necesitan validación dentro de TS3.

El paquete conserva 1.587 recursos anteriores idénticos: cambia el script, ocho JAZZ de asiento, un JAZZ de cocina y tres clips del chef; añade dos claves de la pose izquierda. No se regeneran caja, bolsa, reposición ni probadores. Se mantienen las correcciones de las ranuras de 0.17.1. No se modifican partidas.

## Prueba dentro del juego

Reinicia TS3 y carga una copia de la partida. No hace falta recolocar cocina ni podio. Empieza con visitas nuevas para no conservar una interacción nativa ya bloqueada en la sesión anterior.

1. Ctrl + Mayús + C → `ofbdine start 3` → Enter; cierra la consola y deja correr la simulación.
2. Comprueba que la comida se sirve, el cliente termina el sorbo y empieza a comer, y los siguientes pedidos se preparan una vez cada uno. Observa el agarre de la tapa y los utensilios durante la cocina.
3. `ofbdine status` muestra el progreso; `ofbdine dump` guarda un informe con las etapas recientes y las causas de fallos. `ofbdine stop` termina la observación.
4. Ejecuta `Recoger_diagnostico.cmd` del release 0.17.2. Guarda el ZIP en `D:\TS3_Modding_Diagnostics\restaurant_0_17_2`.

La candidata no se declara validada en el simulador hasta comprobar estos resultados en TS3. Siguen pendientes los canales faciales y de audio documentados en 0.17.0.
