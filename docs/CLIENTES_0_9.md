# Clientes de Abren Negocios — revisión 0.9.0

**8 de octubre de 2026.** Esta revisión reconstruye el núcleo de los compradores de tiendas. No constituye todavía el port completo de todos los clientes de OFB. El restaurante conserva su servicio anterior y necesita una implementación separada de grupos, recepción, mesas, pedidos y cuentas. Las pruebas externas no ejecutan el simulador de TS3.

## Qué cambia al jugar

1. El comprador llega con un motivo de compras independiente del hambre. Mira productos, busca una alternativa mejor, solicita ayuda o realiza una acción de autonomía.
2. El interés se calcula a partir del precio, valor, fidelidad, tiempo de examen y motivo de compras. La barra puede subir, estancarse o bajar. No existe una probabilidad fija universal de compra.
3. Al elegir una unidad, sale del expositor inmediatamente y aparece su cartel de agotado. La unidad real y el precio elegido quedan pendientes de pago. La reposición no espera al cobro.
4. El cliente lleva una bolsa. Puede seguir examinando mercancía: se eliminó el límite artificial de tres artículos. El motivo de compras y los fondos disponibles gobiernan la continuidad.
5. Busca una caja, ocupa su posición de espera y avanza. La selección favorece cajas atendidas y distribuye las colas. Un recorrido bloqueado se reintenta; después de diez fallos se evita esa caja durante diez minutos.
6. La paciencia disminuye y hay penalizaciones sucesivas de fidelidad. Si se agota, deja una compra abandonada que el personal puede recoger.
7. El pago transfiere todas las unidades y cobra una sola vez. Si una transferencia falla, se recuperan los objetos ya movidos. Un cliente que continúa comprando recibe un recibo nuevo y conserva su motivo de compras e historial.

## Decisiones y atención

Las ramas ordinarias reconstruidas son 20% buscar algo mejor, 15% solicitar ayuda, 25% examinar un artículo aleatorio y 40% autonomía. El crítico utiliza sus ramas propias. La autonomía se delega al motor de TS3; no es el evaluador nativo de TS2.

El historial de búsqueda registra tipos de productos **considerados**, incluidos los rechazados. No compara los muebles de la casa del Sim. La traducción de «Find Something Better» conserva incluso el comportamiento de eliminación de elementos de la lista del Lua original. Las cuatro familias de catálogo de TS3 suministran los equivalentes a las listas de GUID de juguetes, electrónica, flores y robots de TS2; ordenar por valor es una adaptación, no la tabla original de identificadores.

El interés no se reinicia por cada lectura. Se conserva durante el examen y se convierte a entero en el punto donde TS2 lo almacena en sus campos. Termina al alcanzar el umbral de compra, después de quince ciclos, tras cinco ciclos de interés vacío o por una interrupción válida. Al comprar aumenta el motivo de compras en 35; al rechazar, en 25. El importe total del cobro aplica después la tabla original de satisfacción de compras.

Las técnicas de atención tienen condiciones y resultados propios, y rendimientos decrecientes por vendedor, producto y técnica: 100%, 50% y 10%, conservando un efecto mínimo de un punto cuando corresponde. Se incluyen venta básica, insistente, ayuda, descuento, deslumbrar, manipulación y mostrar producto. Los rasgos y relaciones de TS3 suministran equivalentes a personalidad y relaciones de TS2. «Mostrar producto» permite elegir otra unidad disponible; el rechazo conserva el interés anterior y la aceptación dirige al cliente al artículo propuesto.

La solicitud de ayuda tiene un estado propio y el vendedor automático la prioriza. Tras 45 minutos sin atención, pierde 50 puntos de fidelidad y decide marcharse. Las técnicas usan conversaciones de TS3; las animaciones originales de TS2 no están retargeteadas.

## Bolsas, cola y abandono

Se convierten seis objetos privados: bolsa transportada y compra abandonada, con tres acabados de precio. Los límites del original son §650 y §2000: exactamente esos importes permanecen en el tramo anterior. Los objetos no se compran desde el catálogo.

Cada caja mantiene su propia cola FIFO. Los puestos se planifican con las comprobaciones de colisión de TS3; cuando la línea recta queda bloqueada se prueban dos giros laterales. La paciencia empieza en 50, baja en pasos de dos y aplica −10, −25 y −50 al cruzar sus umbrales, además de −150 al abandonar. La conversión de esta espera usa el reloj y las interacciones de TS3; no conserva literalmente los ticks del motor de TS2.

La compra abandonada conserva referencias a las unidades sin pagar. Se usa la animación nativa de dejar un objeto en el suelo y el modelo de bolsa colapsada. Al recogerla, el mod procesa los retornos pendientes sin cobrar al comprador. Eliminarla en modo Comprar también recupera su contenido una sola vez. Los objetos fabricados vuelven al propietario; la devolución contable de mercancía de catálogo conserva el mecanismo anterior del mod. La animación exacta de lanzar la bolsa y su caducidad original siguen pendientes.

## Fidelidad, visitantes y crítico

La ganancia por una compra se calcula por el margen de cada producto, no con una recompensa fija por pasar por caja. Se reconstruye el controlador periódico de entorno y pérdida de fidelidad: el entorno positivo evita la restricción negativa, mientras que el entorno negativo y la pérdida por tiempo comparten **el mismo bloqueo de sesenta minutos**. No se mantienen dos temporizadores independientes.

El reclutamiento usa los límites originales por rango, la fidelidad del visitante y la tabla horaria del mundo ordinario. Seleccionar residentes disponibles, mantenerlos en el solar y excluir escuela, trabajo y otros roles son adaptaciones al mundo abierto de TS3. Las ramas específicas de vacaciones y Vida Nocturna no están completas.

El crítico es un Sim que visita y utiliza el sistema de compras. Registra una observación al finalizar cada actividad: +40 si mejora su fidelidad y −50 si empeora. Una reseña se publica al alcanzar ±100 puntos y no deja una cesta sin pagar. Puede conceder «Lo mejor de lo mejor» si su experiencia mejora y alcanza al menos tres estrellas. La placa usa un certificado mural nativo de TS3 y se entrega al inventario del propietario o al familiar. Si ambos están llenos, se conserva el mismo objeto para reintentar. Falta reconstruir por completo la elegibilidad y expiración de reseñas entre aperturas.

## Escaparates

La rama original se ejecuta para transeúntes, no como una compra automática de todos los clientes. En esta adaptación solo se ofrecen interacciones a residentes ociosos que ya están en el exterior de un negocio comunitario; no se interrumpe una acción del jugador, trabajo, escuela ni un rol asignado.

La selección de mercancía mantiene los filtros del Lua: habitación interior que conecta la ventana, indicador de venta exactamente activo y distancia de hasta tres unidades. La probabilidad de mirar es 75%; tras observar, la de pasar a examinar el artículo es 65%. La observación por sí sola no crea una cesta ni realiza un cobro. El recorrido usa el lado exterior de la ventana y las comprobaciones nativas de TS3. La limitación a una tentativa por transeúnte y apertura evita que el mundo abierto vuelva a ofrecer la misma acción en cada alarma.

## Guardar, cargar e interrupciones

La visita, motivo de compras, historial de atención, paciencia, caja elegida y mercancía pendiente se guardan. Al cargar se descartan las interacciones nativas antiguas y se recuperan las referencias de los objetos. Un Sim no acumula copias del mismo rol comercial por sucesivas cargas.

Se comprueba la generación de mundo después de rutas, examen nativo, esperas y confirmaciones. Cambiar de producto durante una conversación interrumpe el examen anterior: ese hilo no puede comprar el artículo que dejó de estar seleccionado. La liquidación del cobro no abre ventanas ni espera animaciones entre transferencia y movimientos de fondos.

## Evidencia y límites

La auditoría usa los recursos BHAV, BCON y Lua de la instalación local de TS2 Legacy Collection, leídos sin modificarla. Las tablas de EP9 se usan como estado final de las actualizaciones instaladas. Fuentes principales:

| Sistema | Recursos originales |
|---|---|
| Interés y fidelidad por precio | Lua `CustomerInterestLevel`, `GetLoyaltyGainFromProfit`, `SocialModifier`, `STRtoBuyBar` |
| Motivo y selección | `7F028F29`, `7FF9F0DE`, Lua `Shop2ShoppingMoitve`, `Shopping - Find Something Better` |
| Atención y repetición | `7FD90EDB:2095/209B` y grupos de cada técnica |
| Cola y abandono | `7FDE81DC`, bolsas `7F7C4C6E/7F4F3C58` |
| Fidelidad | `7F8FA832:1003/1004`, global `04CF` |
| Crítico | `7FED29A2`, visitante `7F028F29:105F` |
| Escaparates | `7F028F29:104B–104E`, Lua `Shopping - Find Obj For Window Shopping` |

La revisión pasa **4.146 comprobaciones en 22 grupos externos**, más **99 controles de recursos de las bolsas** y **134 controles del paquete final**. Entre las comprobaciones diferenciales hay 1.578 casos del Lua numérico, 1.024 combinaciones del algoritmo de alternativas y 216 combinaciones de selección desde ventanas. También se ejecutan métodos actuales de compra, retorno, pago, recuperación y abandono con llamadas nativas simuladas. Los controles de metadatos reflejan la DLL compilada contra TS3. La lectura final verifica 319 recursos, 14 nombres de fábrica, localizaciones, binario probado y archivo de fuentes. Esto no sustituye una prueba dentro del juego.

Pendientes materiales: cadena completa de clientes del restaurante; efectos de conversaciones ordinarias sobre la barra de compra; entradas de deterioro/estado específicas de cada objeto (`Crapness`, actualmente neutral por defecto); ramas de población de otras expansiones; expiración de reseñas y bolsas; equivalencia de animaciones y validación nativa. Estas diferencias impiden anunciar un port 1:1 terminado.

## Prueba recomendada

1. Carga una **copia** de la partida de prueba. Verifica la notificación «Versión 0.9.0 cargada».
2. Coloca la caja exclusiva y deja espacio a ambos lados. Marca diez productos económicos y asigna un cajero ajeno a la unidad doméstica activa.
3. Abre el negocio. Observa una solicitud de ayuda, una compra, bolsa, cartel inmediato, reposición y cobro. La bolsa debe desaparecer después del pago.
4. Usa «Mostrar producto» para sugerir otro artículo. El cliente no debe terminar comprando el anterior por un examen que quedó pendiente.
5. Con varios compradores, comprueba posiciones de espera y avance hacia la caja. Bloquea temporalmente una ruta y luego libérala.
6. Deja la caja sin atención para comprobar impaciencia, abandono y recogida por un empleado de limpieza. No deben cobrarse compras abandonadas.
7. Guarda con una cesta pendiente, sal y carga. Debe conservarse la unidad pendiente, sin duplicarla ni cobrarla al cargar.
8. Cierra mientras un cliente examina. Cambia de familia y vuelve. Comprueba que los antiguos clientes y trabajadores recuperan su autonomía.
9. Para escaparates, usa un local comunitario con mercancía a menos de tres unidades de una ventana exterior. La observación es probabilística.

Conserva los `ScriptError*.xml` que indiquen `OpenForBusiness` si aparece un error. Las rutas, el anclaje de la bolsa en la mano y el certificado requieren confirmación visual del usuario.
