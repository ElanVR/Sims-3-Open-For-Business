# Corrección de la interfaz — 0.4.1

## Problema mostrado en la captura

El juego cargaba el fondo azul, pero no se veían los iconos ni los textos. Además, el panel de negocio ocupaba el mismo espacio que las notificaciones nativas.

La conversión enumeraba los controles desde el fondo hacia el primer plano. Los layouts nativos de TS3 enumeran primero los controles del primer plano; por ejemplo, `TwoButtonDialog` contiene el mensaje y los botones antes del fondo. La versión anterior podía dibujar el fondo por encima de los controles. La vista previa estática usaba el orden contrario y ocultó ese defecto.

## Cambios

- Los cinco layouts usan ahora el orden de capas nativo. La carga también ordena los controles mediante `WindowBase.MoveToFront`, desde el fondo hasta el primer plano, por separado para cada ventana.
- La vista previa interpreta ese mismo orden. Los gráficos, coordenadas internas y estados originales de los botones de TS2 se conservan.
- El panel de negocio reserva espacio bajo el contenedor nativo de notificaciones. La conversión entre coordenadas de pantalla y del HUD respeta el escalado del juego.
- Cada estilo de la fuente original se comprueba mediante el medidor de texto nativo. Si no se puede medir, se usa un estilo preexistente de TS3 para evitar letras invisibles. Esa sustitución se registra en los archivos `OpenForBusinessTrace`: es una alternativa funcional, no una equivalencia tipográfica 1:1. La fuente original permanece en el paquete.

## Comprobación realizada

Compilación contra las bibliotecas originales de la instalación y pruebas de lógica existentes. Se añadieron pruebas que ejecutan el código de ordenación y la recuperación de fuentes con APIs simuladas, además de controles sobre el orden real de los recursos LAYO empaquetados. **Estas pruebas no ejecutan el renderer de TS3.** Los PNG de `Vistas_previas` son renders estáticos, no capturas del juego.

## Prueba dentro del juego

Abre la partida de prueba y entra en la gestión del negocio. Comprueba:

1. Iconos y rango visibles en el indicador circular; texto visible en Información.
2. Panel separado de la notificación de inicio y del resto de mensajes.
3. Iconos de contratación, ventajas y precios por encima de sus fondos.
4. Los botones responden y cancelar mantiene los datos actuales.

Si siguen faltando letras, los registros de esta versión permiten distinguir un problema de fuente de uno de capas. Todavía falta confirmar esta corrección mediante la prueba del usuario dentro del juego.
