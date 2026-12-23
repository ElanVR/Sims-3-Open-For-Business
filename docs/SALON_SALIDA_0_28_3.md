# Salida de peluquería — 0.28.3 candidata

La 0.28.2 solicitaba Exit al grafo compartido desde cada una de las posturas
Standing de los dos Sims. El grafo es unilateral: una petición agenda las
raíces de ambos Sims, el sillón y los accesorios. Exit no tiene arista a sí mismo.

Esta revisión solicita Exit una sola vez desde el cliente, con el timeout nativo
explícito de diez minutos de simulación. Después elimina orígenes que apunten a
esa escena terminada y recupera por separado los dos controladores de Standing.
No vuelve a entregar a esos controladores un origen que solicite otra salida del
mismo grafo. Conserva la devolución a idle y la liberación idempotente de props.

La prueba reproduce dos peticiones con el controlador anterior y rechaza ese
caso; la revisión pasa 72 comprobaciones de ciclo de vida. Es una frontera SACS
simulada: no demuestra que el motor real se bloquee necesariamente en la segunda
petición ni confirma la causa exacta del caso del usuario.

Se añaden trazas de entrada/salida del grafo y recuperación de standing. Las últimas
64 trazas SALON se retienen en memoria, se limpian al cargar y aparecen en los
informes de «ofbcloth dump» aunque el restaurante haya sustituido los XML anteriores.
Los registros disponibles se preservan en original_logs/; solo conservaban actividad
repetida de restaurante y no permiten identificar la fase final de peluquería.

La DLL es el único recurso sustituido; los otros 4091 recursos, incluidos los
20 clips de alineación 0.28.2, son idénticos. Persistencia, reglas de trabajo,
apariencia, pagos y control de reintentos se conservan. No se editan partidas.
Se exige la regresión de 59 suites antes de empaquetar. La salida visible de
ambos Sims después de cambiar de peinado queda pendiente de prueba en TS3.
