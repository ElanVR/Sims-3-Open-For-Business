# Arquitectura de la recreación en TS3

## 1. Un paquete, código nuevo

El paquete contiene un ensamblado C# propio en un recurso S3SA, un XML de activación, tres tablas de cadenas y un mapa de nombres. No contiene objetos ni código ejecutable de TS2. Las ventanas, retratos, miniaturas, animaciones y objetos se solicitan al juego instalado.

Se compila con el compilador de .NET 3.5 contra las bibliotecas originales de TS3. No requiere un proceso externo, servicio, conexión a Internet, WinForms ni una versión moderna de .NET dentro del juego. La investigación de Lua y SimAntics se ejecuta fuera de TS3; sus lectores no van en el ensamblado del mod.

## 2. Separación de responsabilidades

| Archivo | Responsabilidad |
|---|---|
| `Bootstrap.cs` | Activación, eventos del mundo, inyección de interacciones, tarea diferida y mantenimiento |
| `BusinessModel.cs` | Reglas, fidelidad, rango, ventajas, insignias, salarios y libro de cuentas |
| `Registry.cs` | Registro guardable por mundo/solar, datos de stock y talentos por Sim |
| `BusinessSession.cs` | Situación nativa temporal, clientes, trabajadores, reservas y limpieza |
| `Transaction.cs` | Confirmación única, exclusión de reentrada y compensación de errores |
| `Market.cs` | Propiedad, creación, apertura, reposición, compras y transferencias de fondos |
| `Interactions.cs` | Examinar mercancía, caja sincronizada, reposición y entrada por tiempo |
| `BusinessSocial.cs` | Venta, evaluación, contactos, motivación y enseñanza |
| `BusinessUI.cs` | Gestión con `ObjectPickerDialog`, pestañas, retratos y miniaturas |
| `Crafting.cs` | Producción nativa, experiencia y callbacks de estilismo |
| `Services.cs` | Cocina, porciones, entrega y reseñas agregadas |

## 3. Inicio y carga

La clase de activación se suscribe a carga y salida del mundo. La carga agenda una tarea que espera modo Vivir y un Sim activo. No registra profesiones ni abre ventanas durante la pantalla de carga. El mantenimiento corre cada dos minutos simulados, únicamente en modo Vivir.

Cada ciclo del mundo tiene un número de generación. Las tareas diferidas y las interacciones de caja invalidan trabajo de una generación anterior. La inyección elimina la definición propia previa antes de añadirla, para evitar duplicación de menús por cargas o eventos repetidos.

**Pendiente de prueba:** confirmar en el juego que se carga el ensamblado, que la tarea recibe tiempo de simulación y que la suscripción se mantiene equilibrada al salir y volver a cargar.

## 4. Datos persistentes y transitorios

El registro guarda negocios, mercancía, experiencia y ventajas. Un negocio identifica mundo, solar, hogar propietario y Sim responsable. Conserva fidelidad, empleados, deuda salarial, cuentas, carta y configuración.

Las sesiones son situaciones nativas con datos persistentes suficientes para devolver autonomía y saludos si se carga una partida a mitad de visita. Al cargar se liberan las sesiones anteriores y se reconstruye la operación desde el registro. **No se prometen cestas o rutas a medio ejecutar conservadas:** las reservas se liberan y el cliente puede comenzar otra visita.

El recibo distingue `Completed`, que impide pagar dos veces, de `InFlight`, que es transitorio y bloquea reentrada durante la transacción. Las plantillas del catálogo son clones internos fuera del mundo, adjuntos al grupo persistente nativo; se destruyen al retirar la mercancía.

**Riesgo por validar:** referencias de objetos, situaciones, cierre durante animaciones y devolución de participantes en una partida real. La presencia de atributos de persistencia solo verifica estructura, no el serializador funcionando.

## 5. Ciclo de una venta

```text
Llegada → Exploración → Reserva de 1–3 productos → Espera de caja
        → Animación sincronizada cliente/cajero → Transacción → Salida
```

Los clientes jugables deciden su compra en una confirmación nativa. Los NPC usan una probabilidad ajustada por precio, fidelidad, ventas, percepción, contactos y reseña. Es una fórmula de TS3, no la fórmula completa recuperada de TS2.

El artículo permanece en su expositor hasta el pago. La reserva impide que otro cliente elija el mismo. Los compradores NPC pueden seguir mirando después de añadir un artículo, hasta un máximo de tres. Al no quedar productos asequibles, una cesta existente va a caja.

La caja hereda `ShoppingRegister.BuyWithRegister`. Se reutilizan sus posiciones, animación y sincronización; se cambia la resolución de cajero para permitir personal contratado. La transferencia sucede en `PostAnimation` del participante maestro.

## 6. Dinero y objetos

La transacción no muestra ventanas, agenda rutas ni cede ejecución durante el traslado y el pago:

1. Comprueba negocio abierto, propiedad, visita, reservas, objetos y fondos.
2. Intenta trasladar todos los artículos a sus inventarios de destino.
3. Debita el hogar comprador.
4. Acredita al hogar vendedor.
5. Confirma el recibo.

Si falla un traslado parcial, se intentan devolver los artículos ya movidos antes de cobrar. Si falla el cobro o abono, se compensan fondos y objetos de forma independiente. No se espera que la compensación sea infalible: un expositor eliminado o una operación nativa que falle durante la devolución puede impedir restaurar ubicación. Estos errores quedan registrados.

Tras confirmar, el negocio registra ingresos y compras, actualiza fidelidad y marca exposiciones agotadas. Los errores posteriores de decoración o marcador no deben volver a cobrar un recibo confirmado. No se produce dinero sin debitar otro hogar, salvo las ayudas económicas explícitas de ventajas.

## 7. Reposición y elaboración

Los artículos del catálogo usan una plantilla preservada, su coste base y el descuento de proveedor. Se intenta la ranura anterior o una posición válida cercana. Se cobra después de colocar el reemplazo. Los objetos fabricados no se clonan: requieren otro producto real con el mismo nombre de catálogo, presente en el negocio o en inventario autorizado.

El control actual excluye Sims, madrigueras, puertas, computadoras, terminales, estructuras esenciales y objetos con inventario o contenido ocupado. **Todavía necesita una lista de compatibilidad por clase:** igualdad de nombre de catálogo no demuestra igualdad de receta, calidad, genética o todas las variantes de objetos complejos.

Las estaciones de invención, escultura y bots mantienen su fabricación nativa, habilidades y materiales. Las esculturas no otorgan incorrectamente una insignia de juguetes. Las invenciones distinguen juguetes usando el tipo del evento original. Crear un bot produce robótica, pero vender un bot como personaje aún no forma parte de esta versión.

## 8. Personal y autonomía

No se contrata al mismo Sim en dos negocios, miembros del hogar dueño ni Sims con roles de servicio. Durante el trabajo se preservan autonomía y saludo previos, se da un rol temporal de situación y se devuelve ese estado al salir, descansar, renunciar, cerrar o cargar.

Se evita superponer tareas mientras haya otra interacción pendiente. El salario se acumula por tiempo en el solar, con pausas excluidas; los minutos de la pantalla de carga no se cobran. El hogar empresario paga al hogar trabajador. Deuda y satisfacción se conservan.

Un gerente disponible permite operación sin el responsable presente. La gestión remota de TS3 es simulación física, no el cálculo estimado usado por TS2 cuando descarga un solar.

## 9. Cocina, entrega y estilismo

La cocina hereda `Fridge_Have`; conserva ingredientes, preparación, fuego y restricciones nativas. Un cocinero de otro hogar recibe una asignación fija de materiales, que se devuelve si no se inicia la cadena. Esto es una aproximación contable; el coste exacto de ingredientes que ya posee un propietario y los fallos intermedios necesitan más trabajo.

La comida es un `ServingContainerGroup` real. El camarero toma una porción con la lógica nativa y usa la interacción social de entregar comida. El cobro del servicio ocurre solo tras ese gesto. Si los fondos del cliente cambian durante la entrega puede fallar el cobro: aún falta una autorización o reserva de pago previa que preserve la regla de no cobrar un servicio no entregado.

El salón usa `StylingStation.GetMakeover`, su segunda mitad sincronizada y callback de resultado. Ese callback reemplaza el pago predeterminado para evitar cobro duplicado. No se sustituye la profesión nativa de estilista ni se exige que el dueño cambie de carrera.

## 10. Ventajas y equivalentes

Los nombres de las 25 ventajas están separados. Sus efectos de influencia, interés y necesidades se adaptan a TS3. La enseñanza transfiere experiencia de insignia, limitada por la del instructor, sin otorgar puntos de ventajas ni duplicar ayudas económicas.

El proveedor usa el mayor nivel elegible presente y se aplica a reposición. La modificación de modo Comprar y la transmisión de conocimiento de ventajas siguen pendientes. La comparación exacta de las cinco ramas debe hacerse por efecto, no por contar 25 textos.

## 11. Interfaz

El control comercial se carga como dos ventanas no modales hermanas del HUD: un panel compacto y una pantalla ampliada. No altera geometría ni controles nativos. Las secciones separan clientes, empleados, cuentas, información, mercancía y ventajas. Los recursos LAYO son originales y referencian fondos e iconos de TS3, sin incluir esas imágenes en el paquete.

Las callbacks de botones aplazan operaciones de juego mediante Bootstrap.Defer y vuelven a comprobar generación, Sim seleccionado y propiedad. SimChanged oculta el control anterior; Stop elimina ventanas, fotos y listeners. La reconstrucción de la interfaz requiere todavía prueba real del renderer y de su ciclo de vida.

La cuadrícula de ventajas representa las cinco ramas por cinco niveles, con niveles iniciales abajo y verificación de compra contra el nivel seleccionado. La gráfica de caja usa los movimientos conservados del libro; sus 120 entradas no equivalen a toda la contabilidad histórica. La localización completa sigue pendiente: la interfaz actual usa texto español y cabeceras STBL.
