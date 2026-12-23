# Previews 3D — candidata 0.26.2

## Causa del cierre de 0.26.0

El proxy temporal estaba declarado como `Elanvr.OpenForBusiness.ClothingPreviewModel`. Las clases de objetos que recibe la fábrica nativa deben pertenecer al espacio de nombres `Sims3`. La resolución gestionada de `ScriptProxy` no era suficiente para validar ese contrato.

El ejecutable instalado compara los primeros cuatro caracteres del nombre en `0x00D70970`. Para el prefijo incorrecto entra en una llamada recursiva que retorna a `0x00D7099A`, la misma dirección repetida masivamente en el volcado del cierre. El literal de comparación del ejecutable es `Sims3.Store.`; la comparación usa longitud cuatro.

`tools/probe_preview_namespace_0262.py` reproduce las instrucciones originales del ejecutable en un emulador x86 acotado: el nombre antiguo alcanza 32 llamadas sin retornar; el nombre corregido y la clase original `Sims3.Gameplay.CAS.CASGeneticsPreviewSim` retornan en una sola llamada. Se suministran el límite de `strncmp` y el contexto activo. **Esto comprueba esa rama nativa, no la renderización de la escena.** Los bytes, hash del ejecutable y resultados están en `D:/TS3_Modding_Build/OFB/sim_preview_0_26_2/namespace_probe.json`.

La limitación también está documentada por autores de objetos de TS3: [tutorial de Kolipoki](https://modthesims.info/wiki.php?title=Tutorial%3ASims_3_Object_Modding) y [explicación de Nona sobre las clases de objetos](https://nonasims.wordpress.com/2012/05/07/tutorial-how-to-change-the-script-class-of-an-object/).

La retirada de 0.26.1 recuperó la estabilidad, pero no identificó esta causa ni completó el visor 3D. Ese análisis no demostraba que la escena fuera incompatible con modo Vivir.

## Implementación corregida

- Proxy `Sims3.Gameplay.Objects.ElanvrBusiness.ClothingPreviewModel`, con validación del prefijo antes de llamar a la fábrica.
- Visor nativo independiente del Sim real en **Comprar ropa**, **Cambiar estilo / sugerir atuendo** y **Uniformes**.
- Escena visible antes de inicializarla; espera acotada de `SceneLoaded` antes de añadir un modelo.
- Filtros de adulto/joven adulto normalizados a una edad única antes de seleccionar el rig, conservando la edad del destinatario compatible.
- Selecciones asíncronas agrupadas, sin sustituir una selección reciente por un callback antiguo.
- Giro por arrastre, zoom con rueda y cámaras de detalle, cuerpo y lateral en uniformes.
- Cancelación de cargas y liberación de modelo, atuendos temporales, SMC y captura al cerrar o salir del mundo.
- Una solicitud borrada antes de ejecutarse no inicia una escena vacía.
- Trazas `CLOTHING_3D` limitadas por visor: inicialización, carga de escena, creación del modelo, sustitución de atuendo, visibilidad y cierre.

Se mantienen las miniaturas de las prendas. El diálogo compacto de probarse ropa conserva su cuadrícula original.

## Verificación

Compilación contra las DLL del juego; reproducción acotada del código nativo; 35 comprobaciones del controlador, ocho de su integración con los diálogos de ropa, pruebas de uniformes/necesidades y auditoría de los tres layouts. Los límites del motor en las pruebas de C# siguen siendo simulados y se declaran como tales.

El paquete de integración se prepara en `D:/TS3_Modding_Build/OFB/sim_preview_0_26_2/candidate/`. No se publica como entrega verificada hasta comprobar el render en partida. La habilidad `computer-use` no pudo iniciar su sesión (`failed to write kernel assets`), incluso tras reintentar y reiniciarla; por ello la prueba visual requiere intervención del usuario.

### Prueba en TS3

1. Abrir Comprar ropa: comprobar el modelo completo, elegir otra prenda y girarlo arrastrando.
2. Cambiar el filtro de edad/sexo y abrir la cesta; comprobar que el preview corresponde a la selección.
3. Abrir Cambiar estilo y Uniformes: cambiar una prenda y comprobar cuerpo/detalle/lateral donde existan esos botones.
4. Cancelar y volver a abrir; confirmar que el Sim real conserva su atuendo y que el visor vuelve a cargar.

Si falla, conservar el diagnóstico del juego y las trazas `CLOTHING_3D` para identificar la primera fase incompleta. No se debe llamar «render verificado» a un resultado de los dobles o del emulador.
