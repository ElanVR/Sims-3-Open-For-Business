# Peluquería: petición compartida — 0.28.5 candidata

El dump real 0.28.4 conserva un servicio del cliente306 con estilista29207:
la ruta de ambos termina y Start1 vuelve con ready=True, pero Start2 no
registra finalización. No conserva una excepción que pruebe la causa exacta.
Las copias adicionales posteriores solo contienen actividad de restaurante.
Los XML se preservan en `salon_start_0_28_5/original_logs/` del staging de D:.

## Cambio

Las fases y la salida de la escena unilateral se solicitan globalmente,
con actor `null`, como corresponde a una petición para ambos Sims y los
accesorios. La ruta anterior solicitaba cada fase a través del actor x.
El método original de TS3 lee y consume el BridgeOrigin de ese Sim cuando
se proporciona su nombre; puede incorporar espera e interrupción del
controlador de postura. La petición global evita esa dependencia y conserva
la espera nativa de finalización combinada y el timeout.

No se alteran grafos, clips, duración, eventos, UI ni reglas de servicio.
Los 60 nodos Play de las fases previas resultaron idénticos entre 0.28.3
y 0.28.4, por lo que no se vuelven a generar los recursos.

El dump añade SALON_SNAPSHOT, SALON_CHAIR y SALON_WORKER: disponibilidad,
reserva y fase del sillón, elegibilidad, cola ocupada y estado laboral del
empleado. Esto permite diagnosticar rechazos anteriores a la animación,
además de la historia SALON_RECENT. La consulta no inicia ni cancela acciones.

## Recuperación del sillón

La lista nativa de Sims que usan el objeto se guarda, pero Cycle es transitorio.
La carga nativa conserva referencias a Sims válidos. Por ello una partida
guardada con el servicio incompleto puede dejar la silla ocupada sin reserva.
OnStartup limpia esa lista únicamente cuando Cycle es null; una invocación
posterior con un ciclo activo lo conserva. No se limpian listas desde Tick,
Bind ni el diagnóstico. Se preservan precio, estilista asignado y ofertas.
La prueba de recuperación rechaza el OnStartup anterior. Esto demuestra el
caso del código; el dump disponible no enumera aún la lista nativa del sillón.

## Evidencia y límites

La etapa es `D:/TS3_Modding_Build/OFB/salon_start_0_28_5`.
`native_audit/audit.json` documenta 20 comprobaciones del método original
RequestState y comparación binaria de los Play, con fuentes y SHA-256.
Las pruebas de producción comprueban peticiones globales en todas las fases
y salida, rechazan el código anterior y cubren reservas/cobro/diagnósticos.
El gate exige las 59 suites generales antes de empaquetar.

Solo se sustituye la DLL; los otros 4160 recursos son idénticos a 0.28.4.
Se conserva el modal portado y el visor 3D aceptado. No se editan partidas.
La reproducción gestionada demuestra el contrato de petición, no la causa
exacta del bloqueo del motor ni el servicio visible dentro de TS3. Falta
comprobar en el juego un servicio completo y su cancelación.
