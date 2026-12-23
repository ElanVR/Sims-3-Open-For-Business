# Revisión 0.3.1: interacciones ausentes

## Evidencia y alcance

El registro NRaas ErrorTrap de la prueba del 7 de octubre de 2026 a las 14:27:49 incluye `Elanvr_OpenForBusiness` entre las bibliotecas cargadas. Eso acredita que el script entró en el juego, pero no acredita que su inicialización terminara ni que las interacciones se añadieran.

En 0.3.0, el evento de carga abortaba antes de programar la inicialización si el campo privado `kInstantiator` era falso. Este campo sirve para activar el constructor mediante el recurso de tuning. La nueva versión conserva el recurso y el atributo, pero no utiliza el valor como una segunda barrera al cargar una partida. La misma estrategia de inicialización se usa en la implementación local de LlamaEats.

No disponíamos de registros de las etapas de arranque en 0.3.0. Por tanto, la condición encontrada explica un caso reproducible de ausencia general de opciones, pero todavía no demuestra por sí sola que fuera la causa en esta partida concreta.

## Cambios

- Inicialización al recibir la carga del mundo, esperando el modo Vivir y un Sim activo.
- Una computadora que falle al recibir opciones ya no impide añadirlas a los demás dispositivos y Sims.
- Los fallos al iniciar el panel o los indicadores de empleados se registran sin desactivar las interacciones de negocio.
- Se añade «Información del negocio» al menú de un negocio existente.
- La limpieza de opciones tolera entradas nulas y sigue quitando únicamente las definiciones de este mod.
- Notificación temporal al terminar: «Versión 0.3.1 cargada…».
- Registros XML `OpenForBusinessTrace` para carga del mundo, inicio en Vivir y finalización. Son archivos de diagnóstico creados por la API del juego; el nombre físico puede comenzar con `ScriptError` aunque sean etapas correctas. Los errores reales tienen la raíz `OpenForBusiness`.

## Comprobación externa

Una prueba compila y ejecuta el **Bootstrap.cs de producción** con dobles controlables del simulador. Comprueba 15 casos: indicador falso, espera de modo Vivir, un dispositivo averiado, opciones añadidas, limpieza al volver a añadirlas, cancelación de tareas de una sesión anterior y fallos de las interfaces opcionales.

El Bootstrap de 0.3.0 archivado falla el primer caso («false tuning still queues startup»); 0.3.1 pasa los 15. Además pasan las pruebas de dominio, transacciones, presentación y metadatos. Estas comprobaciones no ejecutan el motor nativo y no certifican la apariencia de los paneles.

## Prueba del usuario

1. Abre TS3 y carga la partida de prueba.
2. Selecciona un Sim adulto que esté en su casa, en modo Vivir. La pausa es compatible.
3. Comprueba si aparece la notificación «Versión 0.3.1 cargada».
4. En una computadora o teléfono de casa: **Negocio…**. Sin negocio previo aparece **Abrir Negocio en Casa**; con negocio propio aparecen las opciones correspondientes y **Información del negocio**.
5. Al pulsar el propio Sim: **Smartphone… → Negocio…**.

Si sigue sin aparecer, indica si salió la notificación y en qué solar estaba el Sim. Los nuevos registros permiten distinguir falta de activación, fallo al recuperar datos, fallo al añadir opciones o un menú filtrado por su disponibilidad. No hace falta borrar la partida ni retirar los otros mods para esta comprobación.

El port completo de Abren Negocios sigue siendo experimental y está en desarrollo.
