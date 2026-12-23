# Habilidades e insignias — candidata 0.17.3

## Correcciones

- Los símbolos sobre los Sims y las insignias de la lista conservan sus colores originales. La plantilla del icono nativo de habilidades tenía `ShadeColor=0xff18337a`, azul oscuro. Se copiaba ese tinte a las imágenes de insignias. Ahora se utiliza blanco neutro, tanto en los layouts como al asignar las imágenes. Los 56 PNG originales permanecen idénticos.
- Al volver de Insignias a Habilidades se hace visible el contenedor ScrollWindow y se invoca el `PopulateSkills` real de TS3. El código anterior ocultaba ese contenedor y sólo alternaba la visibilidad del panel completo. El método nativo reconstruye el contenido interior, pero nunca vuelve a mostrar su padre oculto. Esta diferencia se reprodujo ejecutando el algoritmo nativo descompilado.
- Se desplazan juntos la lista, su borde y su fondo para reservar la columna izquierda. La zona vacía de la derecha se ajusta para conservar el límite exterior del HUD. El mensaje de un Sim sin insignias ya no conserva el fondo de una lista de habilidades ni se limita a una caja estrecha. Al quitar el módulo se restauran la geometría y la visibilidad originales.
- Los dos botones laterales reutilizan el arte de las pestañas Habilidades e Insignias del panel derecho del mod. En Insignias se muestran los mismos escudos azules, con los ocho estados de imagen originales; se retira la insignia dorada genérica anterior.

## Verificación

Compilación con las bibliotecas reales de TS3 y cuatro suites específicas aprobadas: reglas de insignias (1363 comprobaciones), ciclo de insignias y panel (59), metadatos nativos (81) y recursos de insignias (365). La prueba del panel utiliza el método `PopulateSkills` real, con límites del motor simulados. Reproduce el fallo anterior y cubre cambios repetidos de pestaña, cambio de Sim, Sims sin habilidades, bebés, infantes, mascotas y limpieza al salir.

El paquete se lee de nuevo tras crearlo. De los 1602 recursos anteriores, 1597 quedan idénticos: sólo cambian el script y cuatro layouts de insignias. No hay nuevos recursos ni cambios de imágenes, mallas, rigs, CLIP, JAZZ o código funcional de restaurante/tienda/probadores. La 0.17.2 permanece como respaldo. No se modifican partidas ni se controla la pantalla o el juego.

Estas pruebas no ejecutan el renderizador ni el sistema de entrada de TS3; la apariencia y los clics deben comprobarse dentro del juego.

## Cómo probarlo

1. Reinicia TS3 y abre Habilidades de un Sim que tenga al menos una habilidad.
2. Pulsa el botón de escudos para ver sus insignias y vuelve al de habilidades. Repite varias veces y cambia de Sim en ambas vistas.
3. Comprueba también un Sim sin insignias: el mensaje debe ser legible y no tapar los botones.
4. Haz una actividad comercial que dé puntos y observa el símbolo de insignia y su +/++: deben conservar el azul claro del escudo y el verde brillante del signo, sin el tinte azul oscuro sobre toda la imagen.
5. Si falla, Ctrl + Mayús + C → `ofbbadge dump` → Enter, cierra la consola y deja avanzar unos segundos. El informe incluye el estado de la interfaz. Ejecuta `Recoger_diagnostico.cmd` de este release y envía el ZIP generado en `D:\TS3_Modding_Diagnostics\badges_0_17_3`.

No necesitas recolocar objetos ni empezar una partida nueva. Se mantienen los límites del sistema de insignias documentados en 0.16.0.
