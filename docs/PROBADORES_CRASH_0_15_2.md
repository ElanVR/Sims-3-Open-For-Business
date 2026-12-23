# Probadores — candidata 0.15.2

## Resultado de la prueba anterior

La prueba del usuario de **0.15.1 falló**: la selección de ropa se abre, pero
después se cancela la acción; ñiqui ñiqui terminó en un crash. Las pruebas
locales anteriores no detectaron esos problemas del motor de TS3.

El crash conservado del 14/10/2026 a las 00:44:44 registra una lectura inválida
de `0x00000003` en TS3W. Ambas acciones llegaron a sincronizarse; se conserva
la etapa «first entry», sin una marca de comienzo de la fase FirstIn. Después
ambas acciones terminaron con resultado falso y se cerró el juego. Esos datos
sitúan el fallo en la inicialización/rechazo/limpieza de la escena. **No
identifican la llamada administrada exacta ni demuestran por sí solos una
causa única del crash.**

Evidencia original preservada en:
`D:\TS3_Modding_Diagnostics\clothing_0_15_1\crash_20261014_004444.zip`.
Lectura de la instrucción nativa y límites del diagnóstico en
`research/clothing/crash_20261014_004444.json` del proyecto.

## Cambios de 0.15.2

1. **Constructor sin llamadas nativas.** `StateMachineClient.Acquire` llama
   `AcquireDriver` con `allowYield=true`. Antes se ejecutaba dentro del
   constructor de la escena de ropa. Ahora la instancia está completamente
   construida y registrada antes de esa llamada, siguiendo el patrón del
   pago aprobado. La escena de pareja se publica además en su reserva antes
   de inicializarse.
2. **Propiedad del controlador.** La interacción obtiene el controlador con
   `AcquireStateMachine` y la escena lo adopta. Al liberarlo se limpia esa
   referencia, se desconectan los handlers y se dispone una sola vez. Una
   adquisición interrumpida por cambio de mundo no enlaza actores del mundo
   anterior.
3. **Cierre antes de finalizar la pareja.** La escena compartida se termina y
   dispone antes de publicar `Done` y llamar a `FinishLinkedInteraction`.
   Antes permanecía vinculada a los Sims hasta después de terminar ambas
   acciones. La limpieza de emergencia continúa siendo no suspendible.
4. **Prendas enlazadas antes de reproducirlas.** El paquete se coloca oculto
   en la mano antes de enlazar su actor al gráfico. Los eventos 100/101 solo
   cambian su visibilidad; no cambian el padre de un objeto cuyo CLIP ya está
   reproduciéndose. Es el mismo principio que corrigió los billetes del pago.
5. **Contrato nativo de espera.** Se utiliza la misma sobrecarga de petición
   de estado que usan pago y reposición. La fuente real de TS3 demuestra que
   ya tiene un timeout predeterminado de 60 minutos Sim; esa sobrecarga no es
   una espera ilimitada. El cambio de outfit continúa ejecutándose fuera del
   evento síncrono original 101.
6. **Trazas para el caso reportado.** Registra retorno del editor, cancelación
   de CAS, resultado de la mezcla del outfit, adquisición, enlaces, entrada
   de cada actor y cada condición que impide comenzar una fase. Al terminar
   una acción fallida escribe inmediatamente el historial retenido, para que
   permanezca disponible aunque ocurra un crash después y no haya cierre
   normal ni oportunidad de ejecutar un dump.

## Verificación y alcance

Compila con las DLL reales de TS3. Pasan 63 suites locales. Las pruebas de
sesión tienen 87 comprobaciones y ahora simulan una adquisición que se
suspende, un cierre durante una adquisición y el rechazo de manos ocupadas.
La prueba del flujo de probadores ejecuta las clases de producción con
límites del motor simulados: 133 comprobaciones. Rechaza finalizar la pareja
mientras siga existiendo el controlador de su escena. Una auditoría adicional
de 16 comprobaciones compara el ciclo con las fuentes nativas reales.

**La 0.15.2 no se ha ejecutado dentro de TS3.** Estas comprobaciones no validan
el simulador concurrente nativo ni demuestran que el crash desapareció. Es una
candidata con correcciones concretas y mejores pruebas/diagnóstico.

Solo cambia el script del paquete. Los otros 1.329 recursos son idénticos a
0.15.1: modelos, rig, texturas, CLIPs y gráficos. El código de pago, bolsa,
reposición y restaurante conserva sus hashes. Los límites del port de ropa
de 0.15.0 siguen vigentes.

## Cómo comprobarlo

Reinicia TS3 para cargar la candidata. Conserva los percheros y probadores
colocados; no se modificó su geometría ni sus slots.

1. Primero prueba **«Probarse ropa»**. Al aceptar la selección debe continuar
   la recogida de prendas y el paso a la cabina. Si se cancela, registra el
   diagnóstico antes de probar otra interacción.
2. Después prueba la pareja en el probador y comprueba que los dos terminan
   la acción, reaparecen y la cabina queda libre. No se declara corregido el
   crash hasta confirmar este resultado en el juego.

Abre la consola con **Ctrl + Mayús + C**, escribe `ofbcloth dump`, pulsa Enter,
cierra la consola y deja correr el juego unos segundos. Después ejecuta
`Recoger_diagnostico.cmd` de esta release y envía el ZIP. También funciona
después de un crash: recoge las trazas y el volcado nativo que quedaron.
El recolector guarda el resultado en `D:\TS3_Modding_Diagnostics\clothing_0_15_2`.

`ofbcloth status` muestra el recuento de percheros y cabinas del solar. Ninguno
de esos comandos crea clientes ni ejecuta escenas de prueba.
