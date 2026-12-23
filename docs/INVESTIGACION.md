# Investigación de Open for Business

## 1. Método y alcance

Se examinó en solo lectura la instalación local de **The Sims 2 Legacy Collection**. Se analizaron EP3, que contiene Open for Business, y EP9, que incorpora revisiones posteriores de muchas rutinas. Se compararon recursos por su tipo, grupo, instancia y hash, evitando asumir que EP3 describe por sí solo el comportamiento final de Legacy Collection.

En TS2 la lógica está repartida entre rutinas SimAntics **BHAV**, tablas de ajuste **BCON**, scripts **Lua 5.0 compilados**, datos de objetos y funciones nativas del ejecutable. Una BHAV no es una clase C# que pueda insertarse en TS3. Se reconstruyen sus reglas y se escriben nuevos controladores para el simulador de TS3. La documentación de [SimAntics](https://modthesims.info/wiki.php?title=SimAntics), [BHAV](https://modthesims.info/wiki.php?title=42484156) y [DBPF](https://modthesims.info/wiki.php?title=DBPF) describe estas capas y formatos.

**Alcance exacto:** desensamblado de recursos y reconstrucción semántica selectiva. No se descompiló completamente el ejecutable nativo de TS2, ni se resolvieron todas las primitivas, llamadas semiglobales o funciones nativas que invoca Lua. Los archivos de investigación locales contienen código de EA y quedan fuera de la distribución.

## 2. Inventario verificable

| Archivo | Recursos totales | BHAV/BCON inventariadas por nombre | Coincidencias comerciales analizadas |
|---|---:|---:|---:|
| EP3 Objects | 82 841 | 37 617 | 980 |
| EP9 Objects | 154 982 | 65 410 | 1 562 |

El filtro incluye negocios, empleados, clientes, ventas, fidelidad, insignias, cajas, reposición, precios, flores, juguetes y robots. **Estas cifras son recursos seleccionados; no equivalen a «todas las funciones del pack entendidas».** No hubo errores de lectura en los recursos seleccionados.

En ObjectScripts se localizaron 233 recursos Lua en EP3 y 561 en EP9. Se desensamblaron 93 y 92 relacionados con negocios, respectivamente, sin errores de lectura. Algunos recursos son bibliotecas reutilizadas por varios scripts.

Un segundo análisis de seis grupos completos incluye el controlador de ventajas, cajas, población de clientes, crítico, máquina de entradas y un objeto de pinturas que reutiliza rutinas de venta. Comprende **333 recursos en EP3 y 414 en EP9**, con **66 cambios** de recursos equivalentes en EP9. El grupo de pinturas **no** es el controlador general de clientes.

### Hashes de los archivos originales

| Archivo | SHA-256 |
|---|---|
| EP3 Objects | `6e60ba1f07db11227021641101bfa548cf8eedeedad75bdc50d4d0f815e4909f` |
| EP3 ObjectScripts | `a724b75cac044bfb537d7f796726c1f052d5624036f52cd650a8bfae1b93ebf1` |
| EP9 Objects | `e2adb07878935d0a44ff8d29459518f81d21996384c4e8748529848480582416` |
| EP9 ObjectScripts | `93e9776821ce00ce3f2170aac1be2a9ddcf428728fc737612f820a9a7a865fd1` |

Son identificadores de la evidencia local, no archivos incluidos en el mod.

## 3. Herramientas creadas

### Lectura DBPF y SimAntics

`ts2_reader.py` lee índices DBPF 1.x, descomprime QFS y conserva los operandos originales de cada nodo. Reconoce encabezados BHAV 0x8000–0x8009 y extrae BCON como enteros cortos con signo. La estructura 0x8009 observada en Legacy tiene un byte de caché antes de nodos de 23 bytes; no se aplicó ciegamente la descripción de formatos anteriores.

Las ramas usan sus representaciones cortas o largas para distinguir salida verdadera, falsa y error. Los códigos de primitivas se contrastaron con la [tabla de primitivas de TS2](https://modthesims.info/wiki.php?title=Primitives). Las llamadas no resueltas quedan identificadas como tales: una etiqueta aproximada no se presenta como una semántica confirmada.

### Lectura Lua

`lua50_reader.py` es un lector propio de bytecode, basado en el formato publicado en [lundump.c](https://www.lua.org/source/5.0/lundump.c.html) y [lopcodes.h](https://www.lua.org/source/5.0/lopcodes.h.html) de Lua 5.0. Lee funciones, constantes, instrucciones y prototipos anidados; comprueba límites y consumo completo del recurso. No ejecuta scripts del juego.

Lua 5.0 coloca los operandos en posiciones distintas a versiones posteriores. Los operandos de constantes/registros usan el límite de pila de esa versión, definido en [llimits.h](https://www.lua.org/source/5.0/llimits.h.html). TS2 llama a Lua mediante su [primitiva 0x007E](https://www.picknmixmods.com/Sims2/Notes/Primitives/0x007E.html), que resuelve el nombre desde una tabla de cadenas y distingue librerías privadas, semiglobales y nativas.

Los scripts `Business-CalculateShopRank`, `Business-WholesaleDiscount`, `Business-RemotePayout`, los de salarios, interés de clientes e inventario de compra proporcionaron evidencia adicional al flujo BHAV. Cuando llaman a funciones del motor como `nBusiness`, esa función no se considera descompilada por haber leído la llamada.

## 4. Modelo funcional reconstruido

### Propiedad y apertura

El negocio combina un solar, su propietario, configuración, empleados y registro de clientes. La apertura activa población y tareas. El cierre detiene la admisión y hace salir a clientes. El personal permanece para limpieza/reposición hasta que se le envía a casa; ambas operaciones se separan en 0.2.0. Una tienda doméstica comparte el solar con la vivienda; exige separar operaciones comerciales de autonomía familiar.

En TS3 la propiedad pertenece al hogar y el mundo continúa simulado. Por ello se usan propiedad inmobiliaria nativa y un Sim responsable. La operación remota debe generar ventas físicas con un gerente, sin duplicarlas mediante una ganancia estimada.

### Clientes y compra

El ciclo comercial abarca llegada, exploración, interés, acciones de venta, reserva de mercancía, caja y salida. La fidelidad es independiente de la relación social. El precio, la espera, la atención y el resultado afectan la experiencia del cliente. La reposición distingue productos del catálogo de unidades elaboradas manualmente.

La recreación inicial mantiene reservas lógicas: un artículo todavía no cobrado permanece en su expositor. Un NPC puede añadir hasta tres artículos y pagarlos juntos. Este límite es una decisión de la versión TS3, no un límite original inferido de TS2.

### Fidelidad y rango

La BCON global `0x0157` y el script de cálculo de rango confirman:

| Magnitud | Valores |
|---|---|
| Puntos de fidelidad | De −1000 a +1000 |
| Umbrales por estrella positiva o negativa | 100, 250, 450, 700, 950 |
| Total de estrellas para rangos 0–10 | 0, 3, 7, 12, 20, 30, 45, 60, 75, 100, 125 |
| Total negativo para rangos −1 a −5 | −5, −12, −20, −30, −50 |

El rango usa la suma de estrellas de los clientes. Lua distingue el rango actual del máximo anterior y actualiza los puntos de recompensa al superar este máximo. La implementación conserva esa separación para impedir conseguir puntos repetidamente perdiendo y recuperando un rango.

La población objetivo por rango no negativo es **3, 3, 4, 4, 5, 6, 7, 7, 8, 9 y 10** clientes simultáneos. En TS3 la población efectiva también depende de vecinos elegibles y rutas posibles.

### Proveedores

La BCON `0x0159` aporta descuentos de **10, 12, 15, 19, 24 y 30%**: base más cinco niveles. El script de proveedores revisa al propietario, su familia y empleados presentes para obtener la mejor ventaja. La implementación aplica esta regla a la reposición del catálogo. **Todavía no modifica compras en modo Comprar.**

### Empleados e insignias

Las rutinas originales separan tarea asignada, salario justo, salario pagado, satisfacción, descanso, despido y renuncia. Las insignias son experiencia especializada, no una copia de habilidades generales. La rutina de gerente relaciona su elegibilidad con varios niveles de insignia.

La versión TS3 conserva siete familias: ventas, caja, reposición, cosmetología, flores, juguetes y robótica. Usa 3/7/12 horas de experiencia para bronce/plata/oro y una bonificación del 5% por nivel de habilidad asociado. **Estos tiempos, bonos y la fórmula salarial son ajustes propios**, no una transcripción exacta de unidades de experiencia de TS2.

### Veinticinco ventajas

Los identificadores y nombres de `RewardNames` confirman cinco ramas: dinero, contactos, percepción, motivación y proveedores. Contactos incluye reputación, red de conocidos, análisis numérico y red ampliada; percepción incluye ánimo, interés, comprador potencial, persuasión y manipulación; motivación incluye influencia, ánimo, discurso y movilización del equipo.

El mod da nombres y efectos separados a cada nivel, pero adapta puntos de influencia, enseñanza y efectos sociales al sistema de TS3. Las ayudas económicas usan §1000/2500/10000/20000/50000 en esta versión; **no se afirma aquí que los cinco importes hayan quedado verificados semánticamente contra todos los flujos originales**. Tampoco se ha implementado todavía la transmisión completa de conocimiento de ventajas.

### Servicios, fabricación y reputación

Restaurantes, estilismo, entradas por tiempo, fabricación y crítica comercial son subsistemas adicionales, con sus propios objetos y estados. No basta con cobrar un importe para considerar portado un restaurante. Faltan la recepción, las mesas, los pedidos sentados y la cuenta.

La versión inicial reutiliza procesos reales de cocina y estilismo; las flores, juguetes y robots se apoyan en recursos nativos de TS3 según la elección del usuario. La reseña diaria actual es una agregación de fidelidad. **No equivale a la visita del crítico comercial de TS2**, cuyas rutinas se han localizado pero aún no reimplementado.

## 5. Conclusión técnica

La evidencia permite reconstruir una arquitectura comercial y varias reglas centrales. No permite afirmar que toda la expansión esté ya reproducida. Las próximas decisiones deben apoyarse en una primera prueba de carga, rutas, caja, objetos y guardado; después se completan servicios, interfaz, ventajas y compatibilidad. La matriz de cobertura mantiene esta distinción por función.
