# Prueba manual de pago — candidata 0.11.7

1. Inicia TS3 con el paquete nuevo. La notificación debe decir **0.11.7**.
2. Usa una copia de la partida y selecciona un Sim que esté dentro del negocio. Abre el negocio y coloca un cajero en su puesto.
3. Abre la consola con **Ctrl + Mayús + C**, escribe `ofbtest start 3` y pulsa Enter. Cierra la consola y deja el juego a velocidad normal, sin pausarlo.
4. Observa tres compras: movimientos de ambos Sims/caja/billetes, un solo cobro y retirada de bolsa/pose al finalizar. Incluye un cajero ajeno al hogar si lo tienes contratado.
5. Consulta el avance con `ofbtest status`. Si un cliente se queda parado o repite el pago, ejecuta `ofbtest dump` mientras ocurre y luego `ofbtest stop`.
6. Ejecuta `Recoger_diagnostico.cmd` del directorio de esta versión y adjunta el ZIP creado en `D:/TS3_Modding_Diagnostics/manual_0_11_7`. Si hubo crash, recopila directamente, sin volver a cargar la partida.

El observador no crea Sims/productos, no fuerza pagos y no controla el juego. PASS requiere tres cobros con mercancías originales realmente almacenadas, fondos correctos, un recibo por cesta y limpieza de ambos roles/bolsa/pose. Un fallo anterior permanece en el informe aunque después haya un pago correcto. El observador termina tras 240 minutos de simulación si no logra el objetivo; `dump` permite capturar el atasco antes.

Los informes contienen `ITEM_TRANSFER` con identidad, destrucción y contenedor de cada producto, y acciones/prioridades pendientes de ambos Sims. PASS financiero no certifica la posición visual de actores ni la calidad de animación: indica también cualquier defecto que veas.
