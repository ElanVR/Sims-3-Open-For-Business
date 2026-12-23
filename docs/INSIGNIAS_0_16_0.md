# Insignias de talento — candidata 0.16.0

## Cómo usarlas

1. Reinicia TS3 para cargar el nuevo script.
2. Abre el panel de habilidades del Sim. A su izquierda aparecen dos botones: **Habilidades** (libro) e **Insignias de talento** (insignia dorada).
3. La segunda vista muestra las insignias obtenidas por ese Sim, con sus iconos originales, nombre y nivel. Pasa el cursor sobre una entrada para consultar sus puntos y el siguiente nivel. La lista se desplaza con la rueda o la barra lateral.
4. Cambiar de Sim actualiza la lista. Las insignias pertenecen al Sim y se conservan entre solares y negocios.

Se incluyen las siete insignias de Abren Negocios: ventas, caja registradora, reposición, cosmetología, arreglos florales, fabricación de juguetes y robótica. Los niveles son bronce, plata y oro.

## Progreso y símbolos sobre los Sims

La experiencia usa la escala original de TS2: **333 puntos para bronce, 666 para plata y 999 para oro**, con un máximo de 1000. No se pierde experiencia al descansar, cambiar de puesto o cerrar el negocio.

Las acciones conceden puntos según sus reglas originales, con diferencias entre cada actividad:

- **Ventas:** puntos por técnica, resultado, insignia previa y la tabla de bonificación de Carisma. Una propuesta rechazada también puede dar experiencia. Bronce habilita descuentos, plata la venta insistente y oro deslumbrar, mediante las interacciones ya existentes del mod.
- **Caja:** práctica mientras se atiende y durante el cobro; además, 20/10/5 puntos por compra cobrada, según el nivel previo. El número de artículos de la cesta no multiplica esa recompensa.
- **Reposición con cartel:** 12/6/3 puntos por reposición completada, según el nivel previo. No se suma una segunda recompensa por tiempo.
- **Percheros:** práctica durante su animación de reposición, con la tasa fija 640 del original. TS2 no aplica la bonificación corporal a ese llamado; se conserva esa diferencia.
- **Recepción del restaurante:** práctica de ventas mientras se atiende el podio, conforme al controlador original del recepcionista.
- **Fabricación y estilismo:** práctica durante las actividades equivalentes de TS3 descritas más abajo. Recibir un cambio de imagen no concede la insignia al cliente.

Se extrajeron los **14 símbolos de progreso con +/++ y los 21 símbolos de obtención de nivel**, además de los 21 iconos del panel. No son mallas: TS2 los presenta como imágenes orientadas hacia la cámara. Los indicadores del mod usan esas texturas originales y desaparecen tras el aviso; no sustituyen el plumbob ni la esfera del empleado.

## Insignias de partidas anteriores

La 0.15.5 usaba minutos de experiencia y umbrales 180/420/720. La primera carga convierte esos datos a la escala nueva, conservando cada insignia ya obtenida y la proporción de progreso entre niveles. La conversión se hace una sola vez. No concede notificaciones de obtención por convertir una partida.

## Prueba y diagnóstico

Prueba primero en una copia de la partida:

1. Comprueba las dos vistas y cambia entre Sims con insignias diferentes, incluyendo uno sin insignias.
2. Realiza propuestas de venta y cobra varias compras con el mismo empleado. Comprueba el progreso y los símbolos sobre él.
3. Repón un objeto vendido mediante su cartel y repón un perchero. Comprueba que los puntos provienen de las actividades correspondientes.
4. Deja descansar al empleado: la experiencia debe detenerse durante el descanso y reanudarse cuando trabaje.
5. Guarda, carga y comprueba que se conservaron los niveles. Vuelve al panel de habilidades normal y verifica que su diario y desplazamiento sigan funcionando.

Abre la consola con **Ctrl + Mayús + C**, escribe uno de estos comandos y pulsa Enter. **Cierra la consola y deja correr el juego unos segundos** para que el diagnóstico se procese desde el reloj de simulación:

```text
ofbbadge status
ofbbadge dump
ofbbadge help
```

`status` muestra niveles y puntos del Sim activo. `dump` guarda los puntos de los Sims registrados, actividades en curso, eventos recientes y estado del panel y los indicadores. Son consultas: no crean Sims, no fuerzan interacciones y no conceden puntos. Usa `Recoger_diagnostico.cmd` de esta versión para recopilar los archivos.

## Qué está verificado y qué sigue siendo una adaptación

El núcleo de puntos, umbrales, tablas de ventas, tasa de caja y diferencias de reposición se contrastó con los BHAV, BCON y Lua de tu instalación de EP3. La compilación usa las DLL reales de TS3. Las comprobaciones locales incluyen 976 casos derivados de instrucciones originales, migración, relojes, cambios de Sim y cierre de la interfaz.

**Esta candidata no se ha ejecutado en TS3.** Las pruebas con interfaces y actores simulados no validan el dibujo, las coordenadas ni los callbacks reales del juego.

Conforme a tu elección previa de usar equivalentes nativos, se utilizan el banco de inventos para juguetes e inventos, la estación de plumbots para nanites/chips/plumbots, la estación de estilismo y la recolección de flores. TS3 tiene recetas, requisitos y habilidades distintos; no se han reemplazado por las recetas de las estaciones de TS2. Las bonificaciones se conectan a Carisma, Lógica, Estilismo, Pintura y Destreza manual según la actividad. La observación de actividades nativas tiene una resolución de medio minuto Sim.

El aviso sobre la cabeza conserva las imágenes originales; su proyección, desplazamiento y fundido de cuatro segundos son una adaptación al HUD de TS3. Los destellos y sonidos específicos del efecto de TS2, sus recuerdos/deseos y el sistema de instrucción de TS2 no están porteados íntegramente. La interacción de enseñanza existente sigue siendo una adaptación. Por ello **no se declara un port 1:1 completo de todo el sistema**.

El motor de pago, sus escenas, posturas de bolsa, animaciones y props se conservan. La integración de caja concede puntos después de la transacción existente y aísla los errores de presentación para que no invaliden el cobro.
