# Auditoría de tiendas de ropa y probadores — mod 0.18.0

Fecha: 18 de octubre de 2026.

## 1. Resultado y alcance

**La tienda de ropa tiene implementado su circuito económico básico y buena parte de los objetos e interacciones, pero su comportamiento todavía no es 1:1 con Los Sims 2.** Las diferencias más importantes se concentran en la decisión de compra, la integración del probador con la exploración del perchero y «Sugerir ropa». También hay una diferencia económica comprobada en la reposición.

Esta es una revisión del código y los recursos. No se ejecutó TS3, no se controló Windows y no se modificaron el paquete instalado ni las partidas. Las animaciones se revisaron como recursos y por su ejecución programada; no se certifica su apariencia en una partida nueva.

### Fuentes contrastadas

- Instalación original: `The Sims 2 Legacy Collection`, recursos de **EP3/Open for Business** y anulaciones de **EP9**.
- Verificación de **693 recursos seleccionados**: 300 de EP3 y 393 de EP9. Todos coinciden con sus extracciones; no son 693 funciones distintas ni una auditoría del ejecutable completo.
- Lógica principal de percheros: grupo `7FE10572`; probadores: `7F48AF7A`; cuatro grupos de percheros, dos de cabinas y tokens de ropa real/simulada.
- La fórmula económica se contrastó además con el bytecode Lua original de `ObjectScripts.package`.
- Mod **0.18.0**: el SHA256 instalado coincide con el de la distribución y las fuentes C# coinciden con el manifiesto de compilación.
- La guía oficial se usó como contraste del flujo visible. Describe el probador como parte posible de la exploración y la sugerencia como una invitación a considerar ropa, no como una compra garantizada. [Guía oficial Prima, pp. 75–76 y 131](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide).

Evidencia reproducible: [procedencia y hashes][sources], [pruebas actuales][tests], [comparación económica][cost].

**Distinción de versiones:** abrigo es una ampliación posterior a EP3. Las funciones de armario `2020/2023` del semiglobal del probador aparecen en la extracción de EP9; no se presentan como funciones introducidas exclusivamente por OFB. Tampoco se cuentan joyería, recuerdos y otros objetos que comparten el semiglobal como funciones faltantes de ropa.

## 2. Flujo original y flujo actual

### En TS2

1. En un negocio propio, se marca el contenido del perchero para vender y se establece su precio. El perchero sigue siendo el expositor; no se compra el mueble completo al elegir una prenda.
2. El cliente considera la ropa. Hay exploración, variaciones de animación y decisión comercial. La sugerencia del vendedor puede dirigir esa consideración hacia una categoría.
3. El uso del probador es una posibilidad, **no un requisito para cada compra**. La interacción original conserva la ropa anterior, toma el prop, busca una cabina libre y ejecuta entrada/cambio/salida. Contiene continuación frente al espejo, retorno y devolución de prendas.
4. Probarse ropa no consume existencias. Las ramas autónomas y Servo pueden ejecutar la coreografía sin cambiar realmente el atuendo.
5. Si se compra, el cliente seleccionable obtiene una selección real de ropa; el NPC ordinario utiliza un token simulado. Una sugerencia aceptada puede conducir a un token real para el NPC.
6. Las existencias bajan al tomar la mercancía. La selección queda pendiente en la cesta y se procesa en caja.
7. Al finalizar el pago se procesa el token. El NPC ordinario no necesita cambiar de aspecto. Para el NPC con ropa sugerida, el token distingue el cambio inmediato de ropa de diario de las demás categorías.
8. El perchero agotado permanece vacío. Se repone su inventario, con cobro por las unidades efectivamente financiadas.

Fuentes locales: `7FE10572:200C,2010,2012,2020,2041,2050,2052,2053,2057,2062–2069,2077`; `7F48AF7A:2001,200A,2018`; tokens `7FD70E5F:1000` y `7F45A2F4:1000`. [EP3][ep3] · [EP9][ep9].

### En el mod

```mermaid
flowchart TD
    A[Cliente considera un perchero] --> B[Mirar ropa y aumentar interés]
    B --> C{Decide comprar}
    C -->|Sí| D[Tomar prendas y descontar stock]
    D --> E[Cesta y caja compartidas con la tienda]
    E --> F[Procesar pago y entregar ropa]
    C -->|No| G[Seguir buscando o marcharse]
    H[Probarse ropa, interacción separada] --> I[Elegir en CAS si es controlable]
    I --> J[Tomar prop y entrar al probador]
    J --> K[Esperar dentro]
    K --> L[Salir y restaurar atuendo]
```

El circuito de compra tiene las piezas principales. La interacción de prueba está conectada a percheros y cabinas, pero **no reproduce la continuación original frente al espejo ni el regreso al perchero**. El controlador comercial programa `ClothingBrowse`; no contiene la continuación explícita `ClothingTryOn` dentro de esa decisión. La autonomía general puede escoger alguna interacción disponible, lo que no equivale a conservar el contexto comercial original.

Referencias: [controlador de clientes][behaviour], [compra y exploración][interactions], [prueba de ropa][tryon].

## 3. Comparación por función

«Presente» indica que existe la implementación; no significa que todas sus rutas se hayan probado dentro del motor.

| Función | Original TS2 | Mod actual | Resultado |
| --- | --- | --- | --- |
| Cuatro percheros y dos probadores | Variantes de ropa/vestidos y cabinas colonial/diseño | Clases, modelos y variantes correspondientes | Presente |
| Inventario del perchero | 10 prendas básico; 15 prémium | 10/15 persistentes | Coincide |
| Marcar para vender | Se vende contenido, no el mueble | Registro especial de stock de ropa | Presente |
| Precio en negocio propio | Un precio por unidad del perchero para las categorías | Precio configurado del perchero | Coincide en principio |
| Compra comunitaria sin propietario | Ruta de compra y precios por categoría | No hay ruta operativa sin negocio registrado/abierto | Ausente |
| Mirar ropa | Animaciones, reacciones y decisión | Interés compartido; secuencia fija de fases | Parcial |
| Probador durante exploración | Puede participar en la consideración del producto | Acción separada; no enlazada por el controlador comercial | Incompleto |
| Espejo y devolución | Continuación, recuperación y retorno al perchero | Sale, restaura y termina | Ausente |
| Probar sin comprar | No consume stock | No consume stock ni entrega una compra | Coincide |
| Cambio durante prueba autónoma | Se puede omitir por autonomía/Servo | Depende de si el Sim es seleccionable; humanos solamente | Adaptado |
| Categorías durante embarazo | El TEST restringe categorías concretas | Maternidad bloquea toda la prueba | Más restrictivo |
| Comprar para sí/para el hogar | Selección real y destinatarios | CAS temporal y destinatarios del hogar | Presente, con adaptación |
| Varias prendas | Cantidad del diálogo y tokens | Selección repetida; precio y stock por cantidad | Presente |
| NPC ordinario | Token simulado sin cambiar armario | `Fake`, sin atuendo real | Coincide |
| Sugerir ropa | Categoría/cliente, social, consideración y eventual compra | CAS previo, conversación Chat y compra dirigida con interés 99 | Diferencia importante |
| Stock al tomar prendas | Se descuenta antes del cobro | Se descuenta al añadir a cesta | Coincide |
| Entrega definitiva | Procesamiento del token pagado | Entrega en transacción, con reversión en fallo | Presente |
| NPC con sugerencia | Token real; tratamiento especial de ropa de diario | Ropa real; vestir diario tras pago | Presente |
| Perchero agotado | Mueble vacío en el mismo lugar | Cambio a modelo vacío; no cartel de suelo | Coincide |
| Reposición parcial | Cobra unidades financiadas hasta capacidad | Puede rellenar parcialmente según fondos | Presente |
| Coste de reposición | Rama Lua de stock de ropa | Multiplicación mayorista general | Diferencia numérica comprobada |
| Valor del mueble según stock | Se reduce con unidades faltantes | No se actualiza el valor del perchero por agotamiento | Falta |
| Empleados reponedores | Atienden percheros parcialmente vacíos | `NeedsRestock` y solicitud especial de ropa | Presente |
| Insignia de reposición | Inicio/fin de práctica y nivel | Práctica de reposición y nivel | Presente; tiempo adaptado |
| Insignia/fidelidad al sugerir | Social comercial original | No usa la resolución comercial de sugerencia | Incompleto |
| Planear/cambiar atuendo | Armario ya adquirido; detalle posterior en EP9 | Selecciona atuendos guardados; no crea compra gratis | Presente, UI adaptada |
| Ñiqui ñiqui/bebé/unirse | Dos participantes, decisión, reacción y efectos | Reserva, escenas, entrada/salida y efectos TS3 | Presente, parcialmente adaptado |
| Cancelación/guardar/cargar | Limpieza y restauración del estado original | Registros de visibilidad/atuendo, liberación y recuperación | Presente; escena no se reanuda |
| Audio/facial/materiales | Recursos originales del motor TS2 | Conversión de cuerpo/objetos; audio/facial y algunos materiales incompletos | No es fidelidad visual total |

## 4. Diferencias concretas y su efecto

### A. «Sugerir ropa» fuerza demasiado la decisión comercial

**Prioridad alta.**

En TS2 el vendedor sugiere una categoría a un cliente. La aceptación del social dirige al cliente a considerar esa ropa; no equivale a haber decidido comprarla. La selección real de la ropa sugerida se resuelve en la rama de compra.

En el mod:

- Se elige la prenda real en CAS **antes** de realizar la sugerencia.
- La interacción usa `SocialInteractionA` con clave **Chat**.
- Si termina esa conversación y siguen cumpliéndose las condiciones, se programa `ClothingSuggestedPurchase`.
- Esa compra establece **`brain.Interest=99`** y toma la ropa.
- No ejecuta la aceptación/rechazo comercial de `Show Item/Suggest Outfit`, ni su resolución específica de fidelidad e insignia de Ventas. Sí ejecuta después la consecuencia genérica de comprar; son eventos distintos.

El cliente todavía necesita fondos y pagar en caja. El problema es que se salta su consideración comercial, no que reciba ropa gratis. También se exige que ya exista una visita comercial en estado Browsing, lo que limita a quién puede sugerirse ropa.

Código: [ClothingSuggest.cs][suggest], especialmente las selecciones previas, la conversación y la compra sugerida. Original: `2063,2064,2066,2057,2069`.

### B. Falta la segunda mitad física de «Probarse ropa»

**Prioridad alta para fidelidad del flujo.**

La rama original no consiste solamente en entrar, esperar y salir. `7FE10572:2010` contiene búsqueda/ruta de espejo, continuación de exploración, segunda gestión de cabina y retorno al perchero con devolución del prop. El código distingue niños y fallos de ruta.

En el mod se recoge el prop y se entra correctamente por una sesión de animación, pero luego hay cuatro esperas temporizadas dentro de la cabina. Sale y restaura el atuendo inmediatamente. No se ve la ropa elegida en el contexto original frente al espejo y no existe la devolución física al perchero.

Además, `CustomerBehaviour.Think` programa exploración/compra del perchero sin esa rama opcional de probador. Hay que conservar interés, producto, categoría y visita durante esa continuación; añadir una acción autónoma aislada no completa el flujo.

Código: [ClothingTryOn.cs][tryon] y [CustomerBehaviour.cs][behaviour]. Original: `2010`, en particular nodos 6–9,16–24,26–27,60–62,72.

**No es requisito que cada prueba manual termine comprando.** Lo que falta es el recorrido y su contexto; no sería correcto añadir automáticamente ropa a la cesta por probarla.

### C. La reposición cuesta §20 menos por prenda

**Prioridad alta por economía.**

Se ejecutó el bytecode Lua original de EP3 y EP9 en el intérprete local, con entradas nativas explícitas, y se comparó con la función C# actual. Ambos originales dieron lo mismo:

| Nivel mayorista | Multiplicador | TS2 por unidad | Mod por unidad |
| --- | ---: | ---: | ---: |
| 0 | 0,90 | §200 | §180 |
| 1 | 0,88 | §196 | §176 |
| 2 | 0,85 | §190 | §170 |
| 3 | 0,81 | §182 | §162 |
| 4 | 0,76 | §172 | §152 |
| 5 | 0,70 | §160 | §140 |

Para valor unitario 200, la rama original equivale a `round(200 * (1 + multiplicador - 0,90))`. El mod usa `round(200 * multiplicador)`. Un perchero básico totalmente vacío cuesta §2.000 sin ventajas en esa rama de TS2 y §1.800 en el mod.

Esto corrige una conclusión del informe antiguo que aplicó directamente el descuento mayorista general. La guía también difiere del código instalado respecto a las ventajas de los expositores; para los números anteriores se priorizan los recursos ejecutables originales, no aquella descripción.

Evidencia: [comparación Lua/C#][cost]. Cadena: `7FD46CD0:0506 → 04C3 → Business - Calculate Restock From Value`. SHA256 de la función Lua en EP3/EP9: `6a33c7616876d7e91f3515a1fedc279c4f793b619eb74a5523e3747c0e7ff6a2`.

Alcance: se ejecutó esa función con sustitutos explícitos para sus llamadas nativas; no se cobró una reposición dentro de TS2 durante esta auditoría.

### D. La confirmación de reposición puede mostrar el precio de una unidad y cobrar varias

**Prioridad media; defecto visible del mod.**

Desde el menú general de stock, `BusinessUI.Stock` ofrece «Reponer por §coste», usando el coste **unitario**. Al ejecutarse, `Market.Restock` delega correctamente en `ClothingRetail.Restock`, que repone varias unidades y cobra el total.

Ejemplo actual: rack vacío de diez unidades, sin ventajas y con fondos suficientes: confirmación **§180**, cobro **§1.800**.

La opción general sólo tramita agotados. «Reponer prendas», directamente en el perchero, y la solicitud del empleado sí admiten stock parcial. No falta toda la reposición: hay una diferencia entre entradas de UI y una confirmación económica incorrecta.

Código: [BusinessUI.cs][ui], [Market.cs][market], [ClothingRetail.cs][retail].

### E. Reglas de prueba más restrictivas y categorías adaptadas

**Prioridad media.**

- El TEST original de embarazo omite ramas concretas de categorías. La implementación rechaza toda la prueba si `IsUsingMaternityOutfits`.
- En TS2 la decisión de cambiar realmente de ropa al probar depende de autonomía/Servo. El mod lo decide con `Actor.IsSelectable`; además limita los actores a humanos. El helper `ChangesOutfitWhileTrying(autonomous,servo)` existe, pero el flujo no lo utiliza.
- El selector de categorías actual tampoco reproduce todas las restricciones de edad/categoría del TEST original; parte de la validez se delega en CAS.
- La ropa interior aparece como opción, pero se almacena como **Sleepwear**, igual que el pijama. No es una categoría independiente.
- «Probarse» reutiliza el selector de compra, que puede preguntar si se quiere vestir la prenda **al pagar**, aunque después desactiva esa opción y nunca está haciendo una compra. Es un mensaje fuera de contexto.

Código: [ClothingTryOn.cs][tryon], [ClothingOutfits.cs][outfits], [ClothingRules.cs][rules]. Original: `7FE10572:2012,2041` y `7F48AF7A:2018`.

### F. El armario conserva una adaptación importante de TS3

**Prioridad de diseño para un 1:1 estricto.**

Se utiliza CAS y una descripción temporal para elegir un **atuendo completo por destinatario**. Al pagar, ese atuendo se inserta en las categorías del Sim elegido. Hay selección de varios atuendos y compra para integrantes del hogar.

No se reproduce el catálogo de prendas adquiridas y compartidas del hogar de TS2 ni su diálogo de compra por piezas. Tampoco se restringe el CAS ajeno al negocio a una colección comprada. Por tanto, «prenda» en el stock del mod significa actualmente una selección completa de atuendo, no necesariamente una pieza de ropa individual.

Eso afecta a selección, reutilización entre Sims, representación del catálogo y significado de la cantidad/precio. Es una adaptación real de arquitectura, no sólo cambiar el aspecto de un diálogo.

El uso temporal de CAS y la entrega al pagar son decisiones correctas para proteger al destinatario; la diferencia está en el modelo de propiedad de la ropa. [Selección][outfits] · [Entrega][delivery].

### G. Falta la tienda comunitaria de ropa sin negocio registrado

**Prioridad media para abarcar todo el contexto original.**

Los precios originales por categoría están extraídos y existen como helper: diario §200, formal §400, pijama §75, bañador §150, deportivo §50 y ropa interior §100. Abrigo §300 es posterior.

Sin embargo, `CanShop` requiere stock marcado, negocio registrado y abierto. El helper comunitario no tiene un consumidor en el flujo de compra actual. Colocar un perchero en un solar comunitario sin negocio no reproduce la tienda pública original.

En un **negocio propio** sí es correcto que todas las categorías usen el precio configurado del perchero. Aplicar allí la tarifa comunitaria sería otra diferencia.

### H. El valor del perchero no baja con su inventario

**Prioridad media para economía y venta del mobiliario.**

El BHAV `2077 Set Current Value` reduce el valor actual del mueble por las unidades que faltan, con mínimo 1. El mod actualiza cantidad y modelo lleno/vacío, pero no replica ese valor del objeto.

Además, el constructor de objetos conserva §3.000 para los básicos, precio de la extracción Base. Las definiciones principales `41A7` extraídas de EP3 los fijan en §2.500. Los prémium mantienen §5.000. Es una diferencia de catálogo frente a la definición OFB, independiente del precio de cada prenda.

Referencias: `7FE10572:2077`, [evidencia de objetos][objects], [construcción de objetos][builder] y [clases de objetos][clothingobjects].

### I. Romance: están los botones y las escenas, pero no toda su resolución original

**Prioridad media para fidelidad; estabilidad debe comprobarse en el motor.**

Existen ñiqui ñiqui, intentar bebé y unirse, con reserva para dos participantes, entrada serializada, cortinas, ocultación, salida y liberación. Están copiados los umbrales numéricos de la decisión y la base del 50% para bebé.

Las diferencias son:

- La lista de parejas y su elegibilidad dependen de filtros románticos nativos de TS3.
- No hay dos relaciones permanentes independientes STR/LTR como en TS2: se reutiliza LTR para STR, con ajuste por contexto negativo.
- Personalidad, necesidades y embarazo pasan por adaptadores TS3; copiar el umbral no hace equivalentes las entradas.
- Se aplican efectos y celos de TS3, sin toda la tabla original de necesidades, aspiración, deseos, recuerdos y relaciones.
- Hay reacción durante la escena según reglas adaptadas, pero al finalizar se ordena además una felicitación a todos los espectadores de la habitación. Eso puede contradecir una reacción negativa anterior.

Original: `7F48AF7A:2004,2007,200F,2011,2013,2016,2017`. Código: [ClothingBoothSocials.cs][socials], [ClothingRomanceRules.cs][romancerules].

No se encontraron en los menús y BHAV de estas cabinas botones independientes de robar ropa, bromas o juego infantil. `PlayIn` significa la interacción romántica; `kickedOut` es una rama de rechazo. No los cuento como funciones que faltan sin evidencia original.

### J. Animaciones y tiempos: activos presentes, coreografía parcial

Los percheros tienen variantes adultas/infantiles, prop de prendas, banquito y modelos vacíos. Las cabinas tienen escenas y animación de cortinas; no son solamente muebles nativos de TS3 renombrados.

La selección de fases de exploración es fija y la reposición usa la sesión compartida de portapapeles/lápiz con una duración adaptada de 3–12 minutos, en lugar de toda la temporización/eventos originales del perchero. La prueba usa las cuatro esperas descritas antes.

Quedan diferencias visuales conocidas en audio, canales faciales, pulso UV de la bombilla del probador moderno y normales de morph. Los cambios recientes de negocio mixto no reconvirtieron esos activos. La geometría y las gráficas tienen verificaciones de archivo anteriores, que no sustituyen una revisión visual actual.

[Conversión de objetos][conversion] · [Sesiones de animación][animation].

## 5. Lo que sí conviene conservar

Estas partes ya existen y no deberían sustituirse sólo porque faltan otras ramas:

- **Compra ordinaria del NPC con token simulado.** No cambiar su atuendo es comportamiento original.
- Stock al tomar prendas, previo al pago; agotamiento independiente del cobro.
- El perchero vacío permanece y vuelve a llenarse; no debe convertirse en el cartel de suelo de una mercancía común.
- Capacidad original 10/15 y reposición parcial por fondos.
- Validación del comprador/destinatario y de cantidad de atuendos.
- Entrega de ropa dentro de la transacción de pago y reversión de la entrega si falla.
- Identificación de las selecciones para no insertar el mismo atuendo dos veces.
- Restauración temporal al cancelar una prueba, sin conservar gratuitamente la ropa.
- Registro persistente de Sims ocultos/atuendo de prueba para recuperar visibilidad al cargar.
- Bloqueo de cabina, pareja y rutas de entrada compartidas, incluida la separación de participantes.
- Empleado de reposición capaz de detectar percheros **parcialmente** vacíos.
- Compatibilidad de la ropa con el negocio mixto actual: ya no requiere un tipo Retail exclusivo. Usa la cesta, caja y contabilidad del mismo negocio del solar.

Guardar/cargar recupera el estado seguro de una cabina; **no reanuda la coreografía de pareja en mitad del movimiento**. Las colas, rutas, eventos y CAS siguen requiriendo contraste dentro del juego.

También hay un matiz de control: la compra manual añade prendas a la cesta sin llamar inmediatamente a `BeginCheckout`; el NPC sí pasa a caja por el controlador cuando termina de comprar. No clasifico ese detalle por sí solo como un fallo de paridad: esta auditoría no ejecutó el controlador nativo completo de salida de compras seleccionables de TS2.

## 6. Pruebas realizadas y lo que demuestran

Se ejecutaron nueve suites actuales sobre las clases de producción, con sustitutos de las funciones del motor:

| Suite | Comprobaciones |
| --- | ---: |
| RetailFlowTests | 123 |
| CheckoutRebuildTests | 534 |
| ClothingRulesTests | 55 |
| ClothingRomanceRulesTests | 1.554 |
| ClothingRuntimeTests | 87 |
| ClothingBoothFlowTests | 218 |
| ClothingCategoryPickerTests | 18 |
| ClothingDiagnosticEpisodeTests | 5 |
| ClothingNativeLifecycleAudit | 21 |
| **Total** | **2.615** |

Todas pasaron. [Resultado completo][tests].

Esto comprueba las condiciones que esas pruebas preguntan: transacción, cantidad, recuperación, reglas numéricas aisladas, ocupación, eventos y limpieza de sesiones. **No demuestra que el flujo completo sea igual al original.**

Ejemplos de huecos:

1. Las pruebas actuales de costes fijaban la fórmula general del mod; al ejecutar la rama Lua original aparece la diferencia de §20.
2. La prueba de umbrales románticos no convierte en idénticas STR, LTR y personalidad adaptadas.
3. Las pruebas de cabina no exigen espejo/retorno al perchero.
4. No hay una prueba integrada de `Sugerir ropa → aceptación comercial → consideración → decisión → compra → pago`.
5. Routing, CAS, animación y concurrencia del simulador se sustituyen; no se verifican un bloqueo o una cancelación reales dentro de TS3.

No atribuyo a esta auditoría una ejecución dentro del juego que no ocurrió.

## 7. Orden de trabajo que se desprende de la comparación

1. **Corregir economía y confirmaciones:** fórmula real de reposición, importe total antes de aceptar, valor del mueble según stock y precio de catálogo OFB.
2. **Reconstruir «Sugerir ropa» sobre el flujo comercial existente:** sugerir categoría, resolver el social original, mantener la decisión libre y elegir el atuendo real cuando corresponda. Conservar el cobro y entrega actuales.
3. **Completar prueba de ropa:** conservar contexto, usar cabina/espejo/retorno, devolver prendas, reintentar otra cabina libre y restaurar ante cancelaciones.
4. **Conectar esa continuación opcional a la exploración del cliente**, con interés y resultado de compra consistentes; no obligar a todos a probarse ropa.
5. **Reproducir disponibilidad por categoría/edad/embarazo** y separar la UI de probar de la de comprar.
6. **Decidir e implementar el catálogo adquirido del hogar** para un 1:1 estricto, incluida la separación de interior/pijama; es más trabajo que añadir un selector.
7. Completar la rama comunitaria sin propietario y las consecuencias sociales del probador.
8. Contrastar el resultado en TS3 con casos de éxito, rechazo, interrupción y guardado. Suavidad, colocación y sincronización requieren esa última comprobación visual.

### Casos de aceptación para una futura corrección

- NPC ordinario: considerar, rechazar/comprar, stock y pago; no cambia gratuitamente su atuendo.
- Sugerencia: social aceptado y rechazado, cliente todavía capaz de no comprar, insignia y fidelidad correctas.
- Seleccionable: varias prendas, destinatario del hogar, cancelación de CAS y cancelación de una selección posterior.
- Prueba: adulto/niño, espejo accesible/inaccesible, dos cabinas, una ocupada, cancelación en cada fase y retorno de prendas.
- Categorías: infancia, embarazo y categorías que sí deben seguir disponibles.
- Rack con 0,1 y varias unidades; reposición sin fondos, parcial y completa; cotización igual al cobro.
- Pareja: aceptar/rechazar, unirse al ocupante, espectadores con reacciones diferentes y liberación de ambos.
- Guardar/cargar con cesta, prueba temporal o escena de pareja; no debe regalar ropa, duplicar cobros ni dejar Sims invisibles.
- Negocio mixto: ropa/objetos/restaurante comparten caja y dinero sin que un Sim ejecute servicios incompatibles al mismo tiempo.

Estos son criterios para implementar y validar después; este informe **no afirma que las funciones ausentes ya estén corregidas**.

## 8. Archivos de evidencia

- [Procedencia de originales y versión instalada][sources]
- [Resultados de las nueve suites][tests]
- [Ejecución comparada de costes][cost]
- [Extractor y comprobación de procedencia][sourcetool]
- [Ejecutor de las suites seleccionadas][testtool]
- [Reproducción de la comparación económica][costtool]
- [Extracción EP3][ep3]
- [Extracción EP9][ep9]

Este informe sustituye las conclusiones económicas de la nota antigua `research/clothing/logic_report.md`. Los recursos originales y las fuentes de producción permanecen como evidencia de lo que se auditó.

[sources]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/audit_0_18_0_sources.json>
[tests]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/audit_0_18_0_tests.json>
[cost]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/audit_0_18_0_restock.json>
[ep3]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/EP3_logic.txt>
[ep9]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/EP9_logic.txt>
[behaviour]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/CustomerBehaviour.cs:61>
[interactions]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingInteractions.cs:5>
[tryon]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingTryOn.cs:30>
[suggest]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingSuggest.cs:53>
[ui]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/BusinessUI.cs:134>
[market]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/Market.cs:189>
[retail]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingRetail.cs:28>
[outfits]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingOutfits.cs:26>
[rules]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingRules.cs:60>
[delivery]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingDelivery.cs:9>
[objects]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/logic_evidence.json>
[builder]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/build_clothing_objects.py:24>
[clothingobjects]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingObjects.cs:6>
[socials]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingBoothSocials.cs:58>
[romancerules]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingRomanceRules.cs>
[conversion]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/research/clothing/ASSET_CONVERSION.md>
[animation]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/src/ClothingAnimationSession.cs>
[sourcetool]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/audit_clothing_sources_0_18_0.py>
[testtool]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/audit_clothing_tests_0_18_0.py>
[costtool]: <C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port/tools/audit_clothing_restock_0_18_0.py>

