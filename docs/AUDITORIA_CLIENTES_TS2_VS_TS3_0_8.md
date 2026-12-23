# Auditoría de clientes: Open for Business frente a Abren Negocios 0.8.0

Fecha: 8 de octubre de 2026. Revisión del código y de recursos locales; sin modificar el mod ni ejecutar una prueba dentro del juego.

## 1. Resultado general

El mod reproduce el ciclo principal de una tienda: atraer clientes, examinar mercancía, retirar productos, mostrar carteles de agotado, cobrar y reponer. También reproduce varias tablas originales de rango, fidelidad y velocidad relativa de caja.

La toma de decisiones de los clientes sigue siendo una simplificación considerable. Faltan especialmente el interés progresivo por cada producto, las peticiones de ayuda iniciadas por el comprador, la fila física con frustración gradual y el uso de la fidelidad para decidir quién vuelve al negocio. Estas diferencias cambian el comportamiento observable aunque los objetos y paneles se parezcan a TS2.

## 2. Qué se revisó y cómo se comprobó la versión

- TS2 Legacy Collection: `EP3/TSData/Res/Objects/objects.package` y su versión posterior en `EP9`. Se contrastaron BHAV, BCON y Lua compilado. EP9 importa porque contiene revisiones del comportamiento original de EP3.
- TS3: `BusinessSession.cs`, `Interactions.cs`, `BusinessModel.cs`, `BusinessSocial.cs`, `Market.cs`, `RegisterRules.cs`, `Registry.cs` y `Services.cs`.
- Los ocho archivos coinciden byte por byte con los incluidos en el archivo de fuentes de la versión 0.8.0.
- El paquete instalado coincide con el manifiesto y el recibo de instalación: SHA-256 `AF40FD5A5E2B75F2FCE90015CA4BAD0ECB4A2583A951C16FFE58419F4D6A8463`.

La evidencia adicional está en `../research/customer_audit/`: desensamblados EP3/EP9, cambios entre versiones, Lua seleccionado e identificadores de las fuentes. Ocupa aproximadamente 5 MB; no se copiaron los paquetes completos del juego.

**Límite:** las llamadas nativas del ejecutable de TS2 y varios operandos de SimAntics no se han reconstruido por completo. Se distingue entre reglas confirmadas y detalles todavía pendientes. Los tiempos de TS3 citados aquí son minutos del juego.

### Corrección de una identificación anterior

La documentación histórica identificó erróneamente el grupo `7F4A60B2` como un objeto de pinturas. Su OBJD es **Script Holder - Shops**, GUID `700CBC8F`, y el envoltorio global de examinar mercancía llama precisamente a ese GUID. El grupo contiene el controlador general de examen, compra, petición de ayuda y reposición. La identidad queda registrada en `controller_identity.json`. Esta auditoría usa la identificación corregida.

## 3. Comparación del recorrido del comprador

### A. Llegada y selección de clientes

**TS2:** el controlador de población combina rango comercial, límites por hora, elegibilidad y una comprobación de fidelidad al seleccionar visitantes. La fidelidad participa en la posibilidad de que un cliente sea elegido para volver.

**Mod:** cada diez minutos intenta atraer a un único Sim elegido al azar entre los que ya están instanciados en el mundo. Debe ser joven adulto o mayor, tener hogar, estar despierto, no estar trabajando ni ocupar un rol incompatible y tener fondos suficientes. No instancia nuevos compradores y no usa la fidelidad para elegirlos. Mantiene el máximo simultáneo por rango, sin reproducir los límites originales por hora.

**Efecto:** acumular clientes fieles mejora su probabilidad de compra cuando están presentes, pero no hace que el reclutamiento los prefiera. La cantidad efectiva depende de qué Sims existan en ese momento en el mundo abierto.

Fuentes TS2: grupo `7F028F29`, BHAV `105C` (proceso), `105E` (población por hora), `101E` (selección de visitante), `1066` (comprobación de fidelidad); BCON `100E`. Mod: `BusinessSession.Recruit` y `Admit`.

### B. Qué producto eligen

**TS2:** hay selección aleatoria de objetos disponibles en habitaciones accesibles y otra rutina para buscar algo mejor, con categorías y GUID de productos usados registrados para el cliente. No toda elección original es determinista.

**Mod:** elige al azar entre todos los artículos del solar que estén disponibles, no estén reservados y quepan en el presupuesto restante de la cesta. No utiliza el historial de categorías o productos del comprador ni filtra primero por habitaciones accesibles; intenta llegar al objeto después.

**Efecto:** los compradores resultan más intercambiables y pueden escoger productos a los que luego no consiguen llegar. No existe el equivalente completo del cliente que busca una mejora concreta.

Fuentes: Lua `Shopping - Get Rand Available Obj For Sale`, `Shopping - Find Something Better`; grupo `7F028F29`, rutina `Look For Something Better`; `BusinessSession.Tick`.

### C. Examen e interés de compra

**TS2:** `Script Holder - Shops`, BHAV `1006`, crea, actualiza y detiene un medidor sobre el comprador. El flujo contiene iteración, animaciones de examen y comparación del interés con 99. Lua `CustomerInterestLevel` utiliza precio de venta respecto al valor, calidad del objeto, motivo de compras, fidelidad, tiempo examinando, reseñas y premios; en el modo de restaurante también consulta el hambre. `Shop2ShoppingMoitve` cambia el motivo de compras al decidir y comprar.

**Mod:** llega a un radio de 1,5 del objeto, ejecuta la interacción nativa de mirar si el objeto admite `IViewable`, espera cinco minutos adicionales y decide la compra mediante una probabilidad. No hay un medidor comercial progresivo ni un motivo de compras equivalente.

La fórmula actual es:

```
probabilidad = 0,72
            + (100 − porcentaje de precio) × 0,003
            + estrellas × 0,035
            + insignia del vendedor presente × 0,04
            + percepción del propietario × 0,02
            + contactos del propietario × 0,01
            + reseña × 0,002
            + interés adicional de conversaciones
```

Se aplican límites: la fórmula base queda entre 3% y 98%, y vuelve a limitarse después de sumar el interés adicional. Con porcentaje 100 y sin bonificaciones, la base es 72%. Es una fórmula propia del mod, no la fórmula original descompilada.

**Efecto:** examinar funciona como una espera seguida de una decisión probabilística. El tiempo no llena una barra y la calidad del producto o la satisfacción de la necesidad de comprar no gobiernan el proceso como en TS2.

Fuentes: Lua `CustomerInterestLevel`, `CustomerInterestTuning`, `Shop2ShoppingMoitve`; BHAV `7F4A60B2:1006`; `Interactions.Browse.Run`, `BusinessRules.PurchaseChance`.

### D. Ayuda y acciones del vendedor

**TS2:** el cliente puede entrar en un estado explícito de necesitar ayuda. Hay tokens que lo identifican, animaciones, búsqueda de personal o mercancía y pérdida de fidelidad asociada a la espera. Las acciones de venta modifican el medidor y existe una rutina de rendimientos decrecientes.

**Mod:** ofrece ayuda, venta, descuento, venta insistente, deslumbramiento y manipulación, pero los compradores no solicitan ayuda por iniciativa propia mediante un estado comercial equivalente. El vendedor automático busca al primer cliente que figure examinando, sin priorizar a quien necesita ayuda. Las acciones usan una conversación nativa genérica y después suman o restan un número a `Desire`. Hay un máximo común de tres intentos por visita; no se reproduce la rutina original de rendimientos decrecientes.

**Efecto:** la atención al cliente tiene menos estados y menos contexto. El comprador no señala de la misma manera que está desatendido. Las distintas técnicas se distinguen principalmente por sus efectos numéricos.

Fuentes: BHAV `7F4A60B2:101C`, `1026`, `1027`; `7FD90EDB:2095`, `209B`; BCON `201D`; `BusinessSocial`, `BusinessSession.NextCustomer`.

### E. Cesta y retirada del expositor

**TS2:** la compra del producto registra los datos de compra y ejecuta la sustitución por el cartel de reposición antes del cobro en caja. Hay operaciones específicas para distintos tipos de mercancía.

**Mod:** `TakeForBasket` retira la unidad real del mundo, la conserva pendiente de pago y crea inmediatamente el cartel de agotado. Este momento del flujo coincide con el original. El precio queda registrado al tomar la unidad.

La diferencia importante es la continuidad: el mod permite **como máximo tres productos**. Después de cada selección, si aún cabe otro producto, aplica una probabilidad del 50% de seguir examinando. Este límite y esta moneda al aire son decisiones propias; no se ha encontrado en las rutinas originales revisadas una regla universal equivalente de tres productos. TS2 actualiza el motivo de compras y los datos de interés al decidir y comprar.

Fuentes: BHAV `7F4A60B2:1006`, `1035`, `100D`; Lua `Shop2ShoppingMoitve`, `ShoppingInventory`; `Market.TakeForBasket`, `Browse.Run`.

### F. Cola y pago

**TS2:** el cliente busca una caja, tiene una posición en la fila, avanza y utiliza rutinas para curvar la cola. Lleva una bolsa de compras y tiene animaciones de impaciencia. Las tablas y ramas contemplan penalizaciones sucesivas de fidelidad: `−10`, `−25`, `−50` y `−150`, según el estado y la espera. El cobro distingue condiciones de Sims seleccionables y tipos de inventario.

**Mod:** mantiene una cola lógica global por orden de llegada. Solo envía la interacción de pago cuando existe un cajero ejecutando `Atender caja` y listo para recibir al cliente. Entonces utiliza el recorrido y la interacción sincronizada de la caja de TS3. Mientras no se despacha la interacción, no asigna un puesto físico de espera a cada comprador.

Pasados 45 minutos esperando, aplica una sola pérdida de 50 puntos y cancela la compra. La velocidad relativa de cobro por insignia sí toma la tabla original `500/350/200/100`, convertida a minutos propios de TS3.

**Efecto:** puede haber clientes que esperan donde estaban mirando mercancía. Una cola lógica funciona para proteger el cobro, pero no produce la fila ni la impaciencia gradual de TS2. La política de selección de caja tampoco reproduce `Find Best Register` y las rutinas originales de distribución y recorrido.

Fuentes: grupo `7FDE81DC`, BHAV `2007`, `200D`, `200E`, `200F`, `2013`, `2014`, `201A`, `2026`; BCON `2004`, `2005`; `BusinessSession.BeginCheckout/TryCheckout`, `RegisterRules.CanDispatch`.

### G. Abandono de compras

**TS2:** existe una rutina `Throw Bag Down` que crea una bolsa física de compra abandonada. Dejar la compra tiene una representación en el solar y un flujo de recuperación.

**Mod:** no crea esa bolsa. Si la compra no se paga, devuelve unidades elaboradas al inventario familiar del propietario; para unidades de catálogo aplica una devolución económica del coste registrado y destruye la unidad pendiente. El cartel permanece y el expositor requiere reposición.

**Efecto:** abandonar una cesta se resuelve automáticamente en inventarios y contabilidad. Falta el objeto abandonado y su manejo físico como parte del trabajo de la tienda.

Fuentes: `7FDE81DC:201B` y objeto creado GUID `D0862F0F`; `Market.ReturnBasket/ProcessReturns`.

### H. Fidelidad y futuras visitas

**TS2:** usa umbrales de estrellas, ajustes por experiencia comercial, precio/valor, atención, espera y otros eventos. Lua incluye `GetLoyaltyGainFromProfit`; también existe una rutina periódica `Customer Loyalty Decay`, invocada desde el controlador. La fidelidad vuelve a intervenir al seleccionar visitantes.

**Mod:** conserva los umbrales de estrellas y rango. La compra completada aporta **50 puntos por cobro**, tanto si se paga un artículo como tres. Las conversaciones y algunos resultados de servicios tienen ajustes propios. No reproduce el cálculo original de fidelidad según precio/valor, todos los eventos originales ni la rutina periódica de pérdida de fidelidad. `LastVisitMinutes` se registra, pero no alimenta una regla de pérdida por tiempo ni el reclutamiento.

**Efecto:** precios y atención tienen un significado diferente para la fidelidad. Dos cestas de distinto valor pueden dar exactamente el mismo aumento, y la selección de futuros clientes ignora las estrellas.

No se ha reconstruido completamente la condición y frecuencia exactas de la rutina original de pérdida: su existencia y llamada están confirmadas; no se afirma aquí que todos los clientes pierdan una cantidad fija cada día.

Fuentes: BCON global `0157`; BHAV `7F8FA832:1001/1004`, `7F028F29:101E/1066`; Lua `GetLoyaltyGainFromProfit`; `BusinessModel.CustomerData`, `Market.Sell`.

### I. Necesidades y autonomía

**TS2:** tiene rutinas comerciales de visitantes, examen, petición de ayuda y espera, además de una protección específica de motivos durante la cola.

**Mod:** conserva las necesidades reales del Sim en el mundo abierto. Al comprador automático se le suspende la metaautonomía; sigue pudiendo tener otras interacciones en su cola. Cualquier interacción pendiente retrasa el siguiente intento de compra. La visita termina al superar 180 minutos, al bajar hambre de −70 o energía de −75, o por condiciones como salir del solar o entrar al trabajo.

**Efecto:** la visita puede interrumpirse por la situación real del vecino. El límite de visita incluye el tiempo desde la admisión, incluso el viaje. No existe una réplica completa del tratamiento original de necesidades dentro de cada estado comercial.

Fuentes: `7FDE81DC:2026` y controlador de visitantes `7F028F29`; `BusinessSession.Admit/Tick/HasPendingInteraction`.

### J. Servicios y reseñas

**TS2:** el restaurante incluye grupos, cola de anfitrión, elección de mesa, comensales y estados de atención. El interés incorpora hambre en modo restaurante. Las reseñas y premios tienen controladores y efectos sobre el interés.

**Mod:** el restaurante elige una receta del menú, prepara o utiliza comida y la entrega al cliente mediante interacciones nativas de TS3. No reproduce la cadena completa de anfitrión, mesa, grupo, pedido y cuenta. La reseña comercial se calcula con las estrellas acumuladas de los clientes, una vez al día tras alcanzar cinco ventas; no es la evaluación de un crítico visitante.

Los locales con entrada cobran por tiempo directamente. Esa implementación no representa toda la decisión de comprar acceso y el manejo físico del dispositivo original.

Fuentes: semiglobal restaurante `7FDFFE55`, por ejemplo `2004/2006/2009/200D/2012/2014/2017`; `Services.RequestDining/Review`, `BusinessSession.ChargeAdmission`.

## 4. Inconsistencias concretas encontradas en el mod

Estas observaciones salen del código. Sus consecuencias exactas dentro de la partida requieren una prueba dirigida.

| Hallazgo | Evidencia | Consecuencia esperable |
|---|---|---|
| Precio personalizado separado del interés | `StockData.Price` usa `CustomPrice`; `PurchaseChance` recibe `PricePercent`. | Cambiar solo el precio fijo afecta al presupuesto/cobro, pero no recalcula directamente el término de precio de la probabilidad. |
| Descuento y prueba de elegibilidad no coinciden | La selección de artículos calcula el precio descontado; `Browse.Definition.Test` exige fondos para el precio sin descuento. | Puede rechazarse una interacción para un artículo que sí cabe en el presupuesto descontado. |
| Interés adicional compartido entre productos | `Desire` pertenece a la visita y no se reinicia al cambiar el artículo examinado. | Persuadir sobre un producto favorece también posteriores productos de esa visita. Falta un interés ligado al artículo. |
| Tarifa de servicios usada en tiendas | `Recruit` exige `FamilyFunds >= max(10, Business.ServicePrice)` para todo tipo de negocio; el valor inicial es 50. | Puede excluir compradores capaces de pagar productos más baratos. |
| Bono de ventas sin atención individual | `Browse.Run` incluye la insignia de un vendedor presente aunque no haya atendido a ese comprador. | La presencia del empleado modifica todas esas decisiones. La fórmula no distingue la atención recibida por cada cliente. |

## 5. Qué ya coincide y qué conviene priorizar

**Coincidencias confirmadas:** retirada del expositor y cartel antes del pago; separación de cesta y cobro; escalas de puntos/estrellas/rango; máximo de clientes por rango no negativo; proporciones de velocidad de caja por insignia. Una tabla idéntica no implica que todos los eventos que la utilizan estén porteados.

Para aproximar la IA al original, el orden recomendado es:

1. Crear interés independiente por producto, progresión de la barra y motivo comercial de compras; usar el precio efectivo y la calidad.
2. Incorporar estados de pedir ayuda, ser atendido y buscar una alternativa, con prioridades claras para vendedores.
3. Implementar posiciones físicas de cola, avance, distribución entre cajas y frustración gradual.
4. Incorporar bolsas abandonadas y su recuperación.
5. Reproducir los eventos de fidelidad y su participación en futuras visitas.
6. Ampliar los estados específicos de restaurantes y otros servicios.

Para una reproducción 1:1 aún deben resolverse las llamadas nativas relevantes y contrastar casos controlados en ambos juegos: tienda sin vendedor, cliente sin ayuda, precios extremos, caja sin cajero, varias cajas, abandono y compra repetida. Esta revisión identifica diferencias verificables; no afirma que se haya descompilado toda la IA del ejecutable.

## 6. Referencias locales para continuar

- TS2 BHAV/BCON: `../research/customer_audit/EP3_customers.txt` y `EP9_customers.txt`; sus JSON conservan operandos y hashes de cada recurso.
- TS2 Lua: `../research/ts2/EP9_Lua_disassembly.txt` y `../research/customer_audit/EP9_customer_Lua.json`.
- Identidad del controlador: `../research/customer_audit/controller_identity.json`.
- Identidad de fuentes del mod: `../research/customer_audit/mod_source_identity.json`.
- Implementación: `../src/BusinessSession.cs`, `Interactions.cs`, `BusinessSocial.cs`, `BusinessModel.cs`, `Market.cs`, `Registry.cs`, `RegisterRules.cs`, `Services.cs`.

Los recursos originales extraídos son evidencia local de investigación y no forman parte del paquete distribuible.
