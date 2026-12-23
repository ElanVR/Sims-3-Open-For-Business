# Examen de productos y atención comercial — 0.30.1

## Estado

Verificación local y entrega candidata. La entrega solo se considera instalada cuando `candidate/installation.json` registra el hash del paquete sustituido con TS3 cerrado. Las pruebas locales no ejecutan la autonomía ni las animaciones nativas del juego.

## Alcance de la entrega

Corrección del ciclo de consideración de compra de artículos de retail y percheros.

### Contraste original

Se contrastaron 106 recursos de EP3/EP9, ocho registros SLOT y dos tablas de interacciones. La evidencia está en `research/original_retail_consideration.json` y `research/ORIGINAL_RETAIL_CONTRACTS.md` de la etapa.

- El examen de ropa delega en el examen comercial genérico. La elección del artículo y su ruta preceden al cálculo inicial y a la barra.
- La ayuda pasiva usa una ruta radial de 2–5 metros hacia una mercancía o una caja, y luego su propia espera sin barra de compra.
- El objeto usado para acercarse y el producto deseado son elecciones independientes. El deseo toma un producto disponible y, como alternativa, el historial de compras.
- Se puede descubrir el producto deseado si está disponible, visible, libre y a una distancia máxima de cuatro metros. La ayuda caduca después de más de 45 minutos, con pérdida de fidelidad, sin obligar a abandonar el solar.
- Las conversaciones comerciales mantienen el vínculo con la decisión del producto y después retoman su examen.

### Cambios

`RetailConsideration` mantiene un propietario temporal por visita, recibo, producto y generación. La barra requiere una interacción que ya haya llegado e iniciado el examen, o su conversación de ventas vinculada. La selección, el trayecto, la ayuda pasiva y las actividades ajenas no activan esa barra.

Los contadores avanzan solo dentro del examen activo y acumulan tiempo simulado real. Una cancelación, el cierre, otro recibo o un cambio de mundo invalidan el proceso; una finalización antigua no borra al sucesor. La suspensión para probarse ropa conserva el interés, oculta la barra y solo la reactiva al volver a examinar el perchero. La compra explícita de coches conserva su interacción contenedora.

La atención al cliente conserva el GUID deseado antes del relevo social. Si no está disponible, no vende el objeto aleatorio que sirvió como destino. Mostrar mercancía difiere su bonificación hasta iniciar el examen y selecciona la interacción apropiada de retail o ropa.

La espera de ayuda no reclama la lista de uso del objeto: en TS2 es una interacción del propio cliente. Esto evita bloquear su descubrimiento o impedir que otro cliente examine el producto.

### Límites de equivalencia

Se reproducen los contratos originales identificados. No se inventa un umbral de personalidad ni una frecuencia de petición activa de ayuda: la puntuación autónoma de esa interacción depende de código nativo de TS2 que las rutinas auditadas no explican. El mod conserva la atención recíproca vendedor/cliente y la rama pasiva comprobada. Los gestos de confusión usan el encogimiento de hombros y desplazamiento de TS3; no se portaron nuevos clips. Esta entrega no declara equivalencia visual completa de las conversaciones.

### Pruebas enfocadas

- 118 comprobaciones en 21 casos sobre el helper y el indicador reales, con dos controles negativos.
- 43 comprobaciones de ayuda y cuatro controles negativos, incluida la reserva indebida del producto.
- 24 contratos de integración de las fuentes reales y dos controles negativos.
- Compilación contra las bibliotecas reales de TS3 y 59 suites de regresión, exigidas por el gate final.

## Conservación de recursos

La base es la 0.30.0 instalada, SHA-256 `96a585b83d338ecaa33439cbe4db7056de3178255cc40da429736dff75316993`.

El empaquetador cambia únicamente la DLL. Conserva los otros 4165 recursos, incluidas las 23 tablas de idiomas y todos los modelos, materiales, swatches, clips y layouts. No modifica partidas.

## Cadena de verificación y entrega

Las herramientas de esta revisión son:

- `tools/prepare_retail_consideration_0301.py`: congela el paquete, las fuentes y los índices instalados de 0.30.0; comprueba que las traducciones coincidan con su snapshot.
- `tools/gate_retail_consideration_0301.py`: exige compilación actual contra el juego, alcance de fuentes revisado, informes enfocados con controles negativos, traducciones intactas y las 59 suites actuales. No ejecuta las pruebas por su cuenta.
- `tools/package_retail_consideration_0301.py`: sustituye un único recurso de script y vuelve a leer el paquete completo para comprobar el resto byte por byte.
- `tools/install_retail_consideration_0301.ps1`: exige TS3 cerrado, valida el hash instalado, respalda 0.30.0 y la caché de scripts, y sustituye el paquete con comprobaciones antes y después.
- `tools/index_retail_consideration_0301.py`: actualiza los índices del proyecto solo después de comprobar el paquete realmente instalado.

Etapa aislada: `D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1`.

## Pendiente de comprobación en TS3

La observación del usuario debe contrastar la llegada al producto, el examen normal, las conversaciones de ventas y las interrupciones en ambas clases de tienda. Los dobles gestionados y la auditoría de recursos originales no certifican la animación o el dibujo del indicador en el motor nativo.
