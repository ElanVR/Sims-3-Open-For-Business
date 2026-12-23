# Animaciones y mercancía en venta — 0.25.3

## Cambios

- Tres clips de recogida de expositores tenían la raíz del Sim invertida: adulto Case/Low y niño Case. Se corrige exclusivamente su orientación mundial y la trayectoria horizontal de esa raíz. El clip infantil Low y las animaciones del Electrón-Ticket ya tenían la dirección correcta. Se conservan los modelos, slots y puntos de ruta aceptados.
- El giro de la plataforma repetía solo la segunda mitad del original: aproximadamente 180°, causando un salto al repetir. El nuevo clip comprende una vuelta completa en 65,499 segundos, con cinco claves de cuaternión interpoladas a velocidad angular uniforme. Se elimina el fundido entre repeticiones del objeto.
- Las bombillas usaban el material y la imagen apagados. Solo su grupo pasa a FullBright con el RGB de la textura original encendida; el alfa, los haces y los demás grupos conservan sus valores. No se añade una luz que ilumine el entorno.
- Los coches expuestos se examinan desde un anillo libre a 5–6 metros del centro de la plataforma, al nivel del suelo. La selección autónoma y la interacción de compra comparten esa ruta. Se elimina la comprobación visual al centro oculto, conservando las colisiones y el fallo de ruta si no existe espacio libre.
- Los artículos en venta bloquean sus interacciones normales y su autonomía mediante definiciones por objeto; las acciones comerciales siguen disponibles. Se actualiza también el mapa de interacciones del motor y se cancelan usos normales que ya estuvieran en cola. En vehículos se guarda y suspende su propiedad residencial para excluirlos de la búsqueda nativa de coche familiar. Se restauran las definiciones y la propiedad al retirar de la venta, entregar al comprador o desinstalar el mod. El registro de propietario es persistente.

## Conservación de recursos

Base: 0.25.2, con swatches confirmados por el usuario. Cambian ocho recursos de animación/material y la DLL. Los otros 3.933 recursos del paquete conservan exactamente sus bytes. No cambian los presets, los compositores, los patrones, los layouts, los rigs, las huellas ni las mallas. Se mantiene el parche de confirmación y persistencia de Crear un estilo.

Las vistas nuevas están en `revisions/0.25.3` dentro de los seis objetos afectados; heredan los recursos de revisiones anteriores. Los exports históricos no se sobrescriben.

## Verificación y límites

El gate ejecuta 275 comprobaciones de assets, 26 comprobaciones del flujo de venta/ruta y las 59 suites de regresión. Compila la DLL contra las referencias originales de TS3. El lector nativo comprueba que el único cambio en cada modelo es el shader de la bombilla. El escenario de entrada de toldos contrasta la implementación histórica y la actual antes de empaquetar.

Las pruebas de ruta, interacción y propiedad usan límites del motor simulados. No se ejecutó TS3: falta comprobar visualmente en juego el giro, la luminosidad, el acceso alrededor de la plataforma y el uso de mercancías. La instalación comprueba que TS3 esté cerrado y respalda el paquete anterior y las cachés generadas. No modifica partidas.

Herramientas: `build_commercial_motion_0253.py`, `verify_commercial_motion_0253.py`, `gate_commercial_motion_0253.py`, `package_commercial_motion_0253.py`, `index_commercial_motion_0253.py`, `install_commercial_motion_0253.ps1`. Lógica: `SaleUse.cs`, `DisplayRouting.cs` y los puntos de integración de Bootstrap, Market y ModRemoval.
