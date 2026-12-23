> Paquete instalado actual: **0.18.0**, con negocios mixtos. Ver `ESTADO_NEGOCIOS_MIXTOS_ACTUAL.md` y `NEGOCIOS_MIXTOS_0_18_0.md`. Conserva los recursos de animación de 0.17.5; la validación en TS3 de esta candidata sigue pendiente.

# Animaciones: candidata 0.17.5 instalada, prueba visual pendiente

16/10/2026. Instalada con TS3 cerrado. Recibo:
`D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.5/instalacion.json`.
Package SHA `7dae4c8aa5b2269d246682b42b404bb3510c6351c7ec9e80ee4f71abeb5f2ee1`;
DLL SHA `c21f52718b9013a00dde11d8f45756767e35abbfd75cbc4a1b5c678bf16d92ae`.
Respaldo reutiliza 0.17.4 exacta y archiva scriptCache. No se controló el juego
ni se editaron partidas. El usuario hace las pruebas en TS3.

## Solicitud y diagnóstico

T pose intermitente al inicio/final y saltos entre animaciones. El usuario
precisa que ocurre sobre todo en restaurante, principalmente en el mesero.
Sin vídeo nuevo ni reproducción en el motor en esta tarea.

La carta hacía End y Reset/Dispose sin Exit. Serve/Drop liberaban carry antes
de Acquire y Helper, operaciones que pueden yield. Los Play finitos tenían
mezcla 0.15 sin ForceBlend; Stop de Sim cortaba a cero. Extremos de dos CLIP
de pedido y dos de servir no son T poses; ángulos en findings.json. No afirmar
que se probó la causa visual exacta de todas las T poses.

Fuente primaria: instalación TS3 JazzData y C# local de StateMachineClient,
Sim.StandingPosture.Idle, BridgeOrigin, JazzResource s3pi. Se guardaron seis
grafos nativos pequeños, NativeBridgeOrigin.cs y native_flags.json en
`research/animation_transitions_0_17_5`. Native flags: 435 Play con ForceBlend,
13 de objetos, 0 con HoldPose y 0 Stop con ForceBlend en JazzData base.
Los nuevos Stop con fade son una adaptación, no una reproducción de un Stop
forzado observado en esos nativos; visual/timing necesita motor real.

## Implementación

- Nuevo RestaurantAnimationBridge.Exit entrega Exit al StandingPosture.Idle
  real mediante BridgeOrigin sin kFastExit, mientras el driver aún vive.
  No fuerza postura, no StopAllAnimation; si sentado/carry/cancelado o sin SMC
  nativo, pide sólo el Exit de escena. Nada yielding añadido a Dispose.
  No publica bridge viejo si cambia generación/postura durante el yield.
- Order, Menu y RestaurantScene usan ese cierre; Menu End ahora pide Exit.
  La selección retenida/confirmación de 0.17.4 se conserva.
- Carry de bandeja permanece hasta terminar adquisición y bind de todos los
  actores de Serve/Drop; Release justo antes de Enter/Start, sin yield entre
  ambos. Sus helpers siguen exclusivos de su escena.
- Overlay `local_ts3_animation_transitions`: 51 JAZZ. Play finitos fuerzan
  mezcla hasta 8/30 s; gestos cortos min(8/30,duración/3). Stop de x/y fuerza
  salida 8/30 s. Stop de objetos y nodos persistentes de restock quedan exactos.
  Bolsa, parcel, bandeja y cashier idle conservan sus grafos/IK/máscaras.
- CLIP, eventos, relojes, velocidad, geometría, materiales, rig, slots y
  transiciones de estados no cambian. No se atenúan brazos arbitrariamente.
  Nuevas trazas ANIM_HANDOFF_BEGIN/END con modo standing/posture_preserved.

## Verificación y paquete

21 suites específicas PASS: Bootstrap, Metadata, CheckoutRebuild, Restaurant
Diagnostics/Handoff/ChefDuty/Seated/ReceptionRoute/Customer/Flow,
ShoppingBagPosture, SoloTradeAnimation, ClothingRules/Romance/Runtime,
ServiceCycles98, AnimationBridge100, Course37, Batch73, Assets4320 y contrato
RequestState nativo13. Dobles de proxy/colas/postura; no ejecutan SACS real.
No se repitieron todas las suites históricas ni se certifica render/1:1.

Audit: 51 grafos, 433 Play editados, 72 nodos cortos, 1461 chunks validados por
lector independiente s3pi. Delta binario sólo permite ForceBlend y tiempos;
después de restaurar esos campos los bytes deben coincidir con 0.17.4.
Fixtures negativos rechazan grafos anteriores y fades excesivos.
Pruebas de producción incluyen pedir repetidamente, carta adulto/niño,
cancelación, cambio de mundo/postura, error al cargar helpers con carry aún
vivo y evento 131 de entrega exactamente una vez.

1602 recursos: script + 51 JAZZ cambiados, 1550 anteriores exactos, 0 añadidos.
Fuentes modificadas: Bootstrap, RestaurantDiagnostics, RestaurantNative,
RestaurantReception, RestaurantServiceScenes; nuevo RestaurantAnimationBridge.
Código de tienda/ropa y resto de restaurante igual a 0.17.4.
Builders `tools/build_animation_transitions_0_17_5.py` y
`tools/build_animation_candidate_0_17_5.py`. Gate
`tools/verify_animation_transitions_0_17_5.py`; report/stamp/log en build.
Instalador `tools/install_animation_transitions_0_17_5.ps1` verifica proceso,
hash de fuente/target/respaldo y copia temporal. Replace atómico con
`[NullString]::Value`; el primer intento con $null se rechazó antes de tocar
el target, que conservó SHA 0.17.4. Reintentó reutilizando el staging exacto
y verificó hash instalado. Nunca borrar un package si falla un Replace.

Futuras candidatas deben partir de 0.17.5 o aplicar este overlay al final.
Los manifests de exportadores antiguos conservan sus recursos previos para
no regenerar movimiento aprobado; usar esos manifests solos quitaría mezcla.

## Siguiente

Usuario abre TS3 y observa varias vueltas del mesero, carta, cocina/servir y
vuelta a idle, después regresión breve de caja/reposición/ropa. No recolocar
objetos. `ofbdine start 3`, cerrar consola, reproducir, `ofbdine dump`; ejecutar
Recoger_diagnostico.cmd del release → `D:/TS3_Modding_Diagnostics/animations_0_17_5`.
Si reaparece, pedir etapa y vídeo corto. No afirmar T pose resuelta o timing
visual certificado sólo por estas pruebas. in_game_tested/runtime_pass=false.
