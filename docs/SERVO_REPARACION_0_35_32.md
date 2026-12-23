# Continuidad de animaciones: prioridad nativa — 0.35.32

## Evidencia nueva y referencia

El usuario confirma mejoras de 0.35.31 pero los cortes visuales permanecen iguales. La corrección de finales de fase no resolvió esa continuidad: no se declara efectiva solo porque sus pruebas simuladas pasaron.

La última exportación, OFBDebug_Export_8C063E5F del 25 de noviembre por la noche, no registra errores OFB. La reparación manual empieza en 21148.561, progresa desde step1 hasta step15, llega a repair0 en 21393.627 y termina en SERVO_REPAIRED21403.387. Por tanto el aprendizaje y finalización anteriores funcionan en esa sesión. Esta exportación no contiene CRAFT_PHASE; no permite medir los cortes de las mesas. El ScriptError de GoHere es FacialNone en otro Sim; no establece un fallo del reparador.

La referencia es docs/PELUQUERIA_0_28_10.md y los recursos aceptados del salón. Allí se corrigieron pulsos a Standing usando el contrato nativo de TattooChair: controlador NormalPlus15000, Play corporal heredando esa prioridad, conservando StandingNormal10000.

## Diferencia encontrada y cambio

Los cinco grafos de las mesas de juguetes/floristería/robótica y ServoRepair/ServoFault contienen 65 Play de x/y con flags32773 (HoldPose + AtEnd + OverridePriority) y prioridad explícita10000. Las mesas adquieren15000, pero OverridePriority anula ese valor para sus cuerpos. El controlador secundario de Servo además se adquiría con Default.

Esta candidata retira únicamente el bit0x4 de esos65 Play, dejando flags32769. Las escenas secundarias ServoRepair/ServoFault adquieren explícitamente NormalPlus; los espectadores conservan Default. Se mantiene el mismo patrón de adquisición de las mesas. No se elimina el controlador Standing del juego ni se le sube prioridad globalmente.

Los cinco JAZZ conservan tamaño y todos sus demás bytes: estados, transiciones, accesorios, clips, tiempos, mezclas y HoldPose. Todos los CLIP, incluidos los marcadores y tres contactos ajustados de31, se conservan enteros. También se conserva aprendizaje, progreso, coste/riesgos de reparación y restauración de la pose apagada. Sin texto visible nuevo: localización existente intacta.

## Validación y límites

La prueba de los controladores reales verifica la prioridad elegida para reparación, descontrol, fabricación y espectadores, además de espera de ambos cuerpos, cancelación, modo, dueño y limpieza no-yield. La fuente exacta31 reproduce y falla la nueva comprobación de prioridad. Los contratos binarios rechazan adquirir15000 sin quitar OverridePriority y quitar el flag sin adquirir15000: ambas partes son necesarias. El lector independiente compara los cinco grafos y la referencia TattooChair/salón, con15 casos negativos.

Los informes efectivos acompañan al paquete: prueba de agua/reparación/pose, nueve gates de robots y59 suites generales tras congelar fuentes. Estas pruebas comprueban recursos y llamadas; no ejecutan el arbitraje de capas de animación del motor C++. La eliminación visual de los pulsos sigue pendiente de una corrida en TS3.

## Paquete e instalación

Cambian Bootstrap y WorkbenchSecondaryScene (282 fuentes totales), DLL y cinco grafos existentes:6 reemplazos,7040 recursos idénticos de7046. El paquete completo sustituye al anterior en Packages, solo con TS3 cerrado. No instalar DLL separada en Overrides. Se conserva0.35.31 y la caché de scripts como respaldo; no se modifican saves.

Para comprobar: observar varios ciclos de reparación manual, descontrol y fabricación en las tres mesas, también con cámara cerca y lejos. Verificar finalización de reparación, postura apagada tras cancelar y finalización/recogida del producto. Activar ofbdebug para conservar contexto. Si persiste un pulso, el video y la traza permiten contrastar fase/idle; no reexportar curvas a ciegas ni declarar resuelto por los tests.
