# Restaurante 0.13.0 candidata — decisión y fidelidad del cliente

## Qué ya existía y qué se conecta

La fidelidad del restaurante ya se guardaba en la misma ficha CustomerData que la tienda: afecta al rango, las visitas futuras y las propinas. Las penalizaciones por espera (45/90 minutos e intervalos de 20), calidad de comida, rapidez de servicio y mal valor ya estaban implementadas. También existían CustomerBrain, las fórmulas originales, técnicas de venta y el ProgressMeter nativo; faltaba conectarlos a la decisión del restaurante.

Ahora el cliente automático considera la oferta mientras revisa la carta en el podio. Su barra sobre la cabeza refleja el interés real: tarifa, hambre, motivo de compras, fidelidad, premio del negocio y tiempo de consideración. Acepta al alcanzar 99; puede rechazar por los límites originales, ayuda desatendida o no poder pagar el plato elegido. Elegir no sirve ni cobra comida. Después de aceptar sigue el flujo actual de acompañamiento, asiento, pedido, cocina, servicio, comida y cuenta.

La ayuda del vendedor y las técnicas existentes influyen en la decisión. Los descuentos quedan congelados como porcentaje individual y no cambian los precios de otros comensales. Se usa la libreta de historial existente para los rendimientos decrecientes al repetir una técnica. No se crean mercancías, reservas de stock ni cestas para representar el menú. Las reseñas del crítico ahora reciben las actividades de decisión, servicio y cuenta a través de CustomerReview.

Los clientes dirigidos por el jugador y los acompañantes de un grupo que solicitó explícitamente comer conservan su elección dirigida. Los pedidos que ya avanzaron al servicio conservan el camino anterior. Reintentos y carga reutilizan la decisión persistida; los marcadores evitan duplicar satisfacción, fidelidad, cuenta o propina. La salida de un cliente que rechaza espera a que termine la interacción de carta/venta, para no cancelar su driver mientras todavía termina.

## Referencias primarias y verificación

Código local extraído de la instalación del usuario: EP9, podio 7FDFFE55:208B/209D (Shopping-SetPrice y Shopping-SetValue=100), interacción compartida de explorar 7F4A60B2:1006, CustomerInterestLevel y tablas originales ya usadas por CustomerRules/OriginalCustomerTuning. El podio vende un servicio a un porcentaje de referencia, no un objeto. La comida favorita/aleatoria se elige después de aceptar.

Compilación real TS3/.NET 3.5 y 51 suites locales PASS. 46 casos nuevos ejecutan las clases de producción para decisión, indicador, técnicas/reseñas y lectura, con dobles del motor nativo; el coordinador tiene 61 comprobaciones y las regresiones de tienda también pasan. Las fórmulas existentes se contrastan con bytecode Lua original. Esto no ejecuta el simulador de TS3.

540 recursos: sólo cambia el script respecto de 0.12.9; los 539 recursos gráficos/UI/animación anteriores son idénticos. Las clases protegidas de pago, bolsa y reposición de 0.11.7 permanecen exactas. No se reconstruyeron modelos ni clips.

## Prueba dentro de TS3

Reiniciar después de instalar. No hace falta recolocar ningún objeto. Abrir el restaurante y observar clientes nuevos automáticos:

1. Llegan al podio y consideran la carta con la barra sobre la cabeza.
2. Si aceptan, desaparece la barra y continúa acompañamiento → sentarse → pedido → comida → cuenta → limpieza del camarero.
3. Si rechazan, salen sin generar comida ni cuenta. En un grupo parcial continúa el resto.
4. Ayudar o recomendar comer aquí modifica el interés; una oferta individual no cambia la tarifa general.
5. La fidelidad del cliente sigue disponible en el panel existente. Comparar varias visitas y tarifas; no esperar que todos acepten una oferta cara ni que todas las barras nazcan vacías.

El observador pasivo inicia automáticamente. Si hay un problema, `ofbdine dump` en Ctrl+Mayús+C es opcional; cerrar consola, despausar y esperar cuatro minutos Sim. Ejecutar Recoger_diagnostico.cmd de esta release para el ZIP en D:\TS3_Modding_Diagnostics\restaurant_0_13_0. Las trazas nuevas registran DINING_CONSIDERATION_BEGIN, DINING_INTEREST, DINING_ACCEPTED/DECLINED y los porcentajes/estados persistidos.

**Candidata sin prueba de ejecución en TS3.** La observación previa del usuario es favorable para el flujo base de 0.12.9; no certifica esta integración nueva. El port 1:1 global sigue abierto: bandeja/lote de grupo, escenas originales completas de recepción, carta sentada/vasos, propina, huida/captura, caras y sonidos. TS3 no tiene el motivo Comfort ni la personalidad numérica TS2; siguen sus adaptadores documentados.
