# Confirmación y persistencia de estilos — 0.25.2

## Fallo observado

La 0.25.1 corrigió los enlaces TXTC: las miniaturas y la previsualización ya
mostraban colores distintos. En el juego, Crear un estilo marcaba el preset como
«no válido» y cancelaba el cambio al confirmar. Esa entrega no resolvía el flujo
completo de aplicación.

Las recetas privadas solo declaraban texturas Atlas/AtlasSpec, sin canales de
patrón ni bloques de patrón en los presets OBJD. El código original
`Sims3.Metadata.Complate.SetupDesignSwap` rechaza explícitamente un material sin
canales habilitados. La comprobación anterior de enlaces no cubría esta fase.

## Corrección

Se conservan los 158 presets y sus texturas TS2. Se añade un canal funcional de
Crear un estilo, con su declaración estándar, activación, enlace, rotación y
escala. Cada preset contiene un bloque nativo `solidColor_1` con color blanco.

El compositor dibuja el atlas original y multiplica únicamente su RGB por el
patrón. Blanco conserva exactamente el color original; cambiar el patrón sí
afecta a las piezas recoloreables. Alpha, vidrio, mapas especulares y shaders
conservan sus datos. No se añade un canal decorativo sin efecto.

Los patrones compilados usan el tipo nativo `0341ACC9`. Los 57 compositores
difusos enlazan esos 30 patrones privados; los especulares permanecen idénticos.
Se modifican 34 recetas XML y 34 catálogos, sin modificar modelos ni la DLL.

## Pruebas

El ejecutable de prueba carga **Sims3Metadata.dll y SimIFace.dll originales**.
Precarga sus XML en la caché nativa de metadatos y registra las llamadas IWorld
con un proxy. Ejecuta los métodos originales de parseo, SetupDesignSwap,
serialización, ApplyToObject y lectura posterior del preset.

- Los 158 presets de 0.25.1 son rechazados antes de enviar materiales.
- Los 158 presets nuevos envían el patrón y los compositores, confirman el estilo
  y conservan los valores al serializar y volver a leer el preset guardado.
- Siete presets originales, de una mesa auxiliar y un mostrador, pasan como
  controles positivos con sus canales nativos.
- Se resuelven todas las referencias a patrones y se conservan los valores de
  las texturas elegidas. La multiplicación por blanco conserva RGB y alpha.
- Se compara nuevamente el escenario histórico/actual de entrada de toldos.
- La evidencia de las 59 suites de regresión se reutiliza solo si sus entradas
  completas y la DLL son idénticas; de lo contrario se vuelve a ejecutar.

El proxy IWorld sustituye el motor: **esto no constituye una prueba gráfica
dentro de TS3**. La confirmación visual en el juego sigue pendiente.

## Instalación y objetos existentes

La entrega respalda el paquete 0.25.1 y las cachés regenerables de compositores
y miniaturas. No modifica partidas guardadas. En objetos ya colocados, elegir
de nuevo una variante del catálogo incorpora el bloque de patrón nuevo al estilo
que estaba guardado en el objeto.

El paquete conserva 3.787 recursos anteriores sin cambios, reemplaza 125 y añade
30 patrones; contiene 3.942 recursos. Los modelos, UV, rigs, slots, animaciones,
huellas y la lógica de negocios mantienen sus bytes anteriores.
