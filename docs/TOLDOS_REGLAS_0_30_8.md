# Toldos 0.30.8: apoyos, vista de paredes y Ctrl

El usuario confirmó los anclajes 0.30.7 y señaló postes innecesarios en toldos
adosados. Esta revisión conserva las posiciones por estilo y todos los modelos.

## Casos revisados de apoyos

Se contrastaron los CRES/GMDC originales: 156 piezas en los trece estilos.
HCap, HCorner, QCap, HExt, QExt y Tile no incluyen postes; HCapPole incorpora dos,
HT/HCross cuatro, QT dos y QCross uno. Pole es el poste independiente. El informe
`original_rules.json` conserva hashes, modelos y recuentos por estilo.

La guía oficial, páginas139-140, distingue los toldos independientes y las
franjas adosadas, dibujadas paralelas a la pared con una casilla de fondo:
[Prima, capítulo14](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide).

El error confirmado estaba en Make: seleccionaba HCap sin postes al encontrar
una pared, pero después añadía postes sueltos como si fuese independiente. Ahora
una casilla apoyada en pared no recibe esos postes adicionales. Se comprueban
franjas de1,2y7casillas en cuatro orientaciones, paneles independientes, tramos
estrechos y extensiones que se alejan de la pared. Las esquinas exteriores
alejadas de la pared conservan sus soportes. Las uniones no duplican los parales
que ya contiene su modelo original. No se elimina indiscriminadamente todo el
soporte de un conjunto por estar conectado a una pared.

ToolSupportVersion2 reconstruye gratuitamente los conjuntos anteriores al
abrir Construir/la herramienta. Conserva casillas y saldo; el fallo revierte a
los objetos previos y la revisión siguiente es idempotente.

## Visibilidad en los tres modos

AwningVisibility sigue IHudModel.WallMode y WallModeChanged, el modelo compartido
por los pucks de Vivir, Comprar y Construir, también mediante atajos. Solo WallsUp
permite mostrar el modelo; WallsCutaway y WallsDown lo ocultan. Cubre cubierta,
apoyos, previews y toldos antiguos que no fueron creados con la herramienta.

El callback solo invalida estado. Las actualizaciones se agrupan y difieren al
simulador. Los nuevos objetos se registran antes de AddToWorld y al iniciar su
script. Se aplica únicamente HiddenFlags.Model, preservando Footprint y Darklot.
WallViewHidden recuerda la propiedad de ese bit para recuperar partidas guardadas
con paredes bajadas; un ocultamiento previo ajeno no se retira. El cierre libera
suscripciones y tareas antiguas se invalidan por generación y época. ofbdebug
registra AWNING_WALL_VIEW al cambiar de modo.

## Herramienta única

Se retiran el control0xD0FB9024 y su estado persistente EraseMode. Ctrl+arrastrar
conserva la misma confirmación y devolución de fondos. Al soltar sin Ctrl vuelve
la previsualización normal. El botón de construir y sus textos existentes se
conservan; no se añaden cadenas ni se modifican los23STBL.

## Evidencia y límites

- Compilación contra las DLL instaladas: IHudModel, WallMode y HiddenFlags.
- Replays del constructor, cuatro orientaciones y trece estilos, migración,
  rollback, entrada/captura/Ctrl, visibilidad y limpieza de eventos.
- Controles negativos con constructor/UI exactos0.30.7: postes en la franja
  adosada y botón de borrar todavía presente.
- Regresión de Atrás, navegación,40reaperturas y ciclo de Layout0.30.6 aceptado.
- Las59suites generales y lectura completa posterior del paquete. Solo S3SA y
  el catálogoLAYO cambian:4164recursos idénticos, incluidas geometrías y STBL.

El control del ordenador no pudo iniciar: failed to write kernel assets (os
error3). No se ejecutó TS2 para observar variantes adicionales ni el renderer de
TS3. La omisión en franjas adosadas se contrasta con el caso confirmado por el
usuario, la separación de modelos originales y la guía. No se afirma haber
extraído el algoritmo C++ de TS2 ni demostrar todos sus casos nativos con dobles.

Etapa: D:/TS3_Modding_Build/OFB/awning_rules_0_30_8. La prueba visual pendiente debe
incluir pared adosada, extremo independiente, paredes completas/recortadas/bajas
en Vivir y Construir, Ctrl para borrar, guardar/cargar y reapertura del catálogo.
