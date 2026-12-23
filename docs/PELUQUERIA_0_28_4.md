# Peluquería: editor y ciclos de trabajo — 0.28.4 candidata

## Evidencia del juego

Se preservaron los XML de la sesión 0.28.3 en `original_logs/` de la etapa
`D:/TS3_Modding_Build/OFB/salon_runtime_0_28_4`.
El cliente 152 termina en `Appearance selection`, con completed/settled false;
su salida compartida y la devolución a Standing sí llegan a completarse.
El cliente 148 llega a `Appearance failure` y `Work 1`, pero no al resultado.
El registro confirma esas fronteras; no conserva una excepción nativa que
demuestre la causa exacta de cada interrupción.

## Editor

La implementación anterior abría CASMirror de TS3. Esta revisión lo sustituye
por un modal propio basado en el layout original EP3 `A99D8A11:8C159280`,
con marco, paneles, iconos y botones originales. Los recursos extraídos tienen
TGI, archivo fuente y SHA-256 en `assets_manifest.json`. Se utilizan las partes
instaladas en TS3 y el visor 3D aceptado 0.26.5, sin modificar ese controlador.

Permite peinado, cinco tintes, maquillaje por zona, gafas, maquillaje de fantasía,
cejas, vello corporal y barba/bigote. TS3 no separa barba incipiente en otro
BodyType; su pestaña original se usa para el vello corporal. Las partes se
filtran por edad y género. El catálogo tiene doce diseños por página, selección
persistente y eliminación por categoría. No se crean Sims residentes ni se
cambia el estado global a CAS.

Solo se componen atuendos temporales durante la edición. La aceptación copia
el resultado antes de que ModalDialog destruya su ventana. La transacción
existente instala apariencia, preserva ropa/cuerpo/identidad y referencias de
armario/uniforme, confirma al completar el servicio o restaura al cancelar.
Los snapshots de color son copias independientes para que probar un tinte
no modifique el color del cliente.

## Animación

Cada ciclo solicitado tiene un destino diferente: `Loop`, `Work1`…`Work4`.
Todos usan exactamente los seis Play originales de Loop, sus clips, velocidad,
flags, poses y eventos. Se mantienen los 2–5 ciclos según insignia. Esto elimina
las peticiones sucesivas al mismo destino de SACS que coinciden con la frontera
del segundo atasco registrado; el motor real todavía debe validar el resultado.
No se acortan las animaciones ni se cuentan callbacks de props como si fueran
una señal de terminación por actor. Cada petición tiene un límite nativo de
diez minutos de simulación. Se mantiene la única salida compartida 0.28.3.

Las trazas SALON retienen apertura/cierre del editor, aceptación, principio y
fin de cada estado y excepciones. `ofbcloth dump` vuelve a incluirlas aunque
otros diagnósticos sustituyan los XML de traza independientes.

## Verificación y límites

Pruebas de transacción, modal con XML real y orden nativo de cierre, ciclo de
vida de animación, recorridos por insignia y lectura binaria de ambos grafos.
Los controles negativos detectan la ruta anterior de CAS y las peticiones
repetidas al mismo destino. El gate exige además las 59 suites generales.

Se sustituyen únicamente la DLL y los dos JAZZ de peluquería y se añade el UI
privado. Los CLIP de alineación 0.28.2 y los demás recursos anteriores se
conservan byte por byte. No se editan partidas. Las pruebas gestionadas y la
imagen estática del layout no ejecutan rutas, sincronización o render de TS3;
la confirmación de un servicio completo dentro del juego queda pendiente.
