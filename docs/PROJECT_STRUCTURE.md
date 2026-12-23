# Arquitectura del proyecto

## Fuentes y responsabilidades

El mod continúa siendo una sola DLL. Las carpetas agrupan responsabilidades; no crean assemblies nuevos ni cambian la lógica.

- `modules/core`: ciclo de vida, datos persistentes, coordinación de negocios y herramientas de Comprar/Construir.
- `modules/shared`: comportamiento compartido de clientes, empleados, insignias, bolsas y objetos comunes.
- `modules/retail`, `clothing`, `restaurant`, `ticket_venues`, `services`: comportamiento de cada tipo de negocio.
- `ui`: ventanas, HUD, indicadores, layouts XML y texturas de interfaz, agrupados por componente.

Los archivos que contienen adaptadores de varios objetos siguen juntos. Por ejemplo, `CommercialObjects.cs` se comparte entre muchos modelos. Dividir clases o reescribir sus dependencias habría sido un refactor funcional; esta organización conserva sus bytes.

## Carpeta de un objeto

```text
objects/nombre/
  README.md
  object.json
  scripts/                 Scripts propios o enlaces documentados a lógica común
  source/geometry/         Recetas exportadas, cuando existen
  models/render/           MODL y MLOD usados por el paquete
  models/rig/              Esqueleto
  models/placement/        Footprint y slots
  models/references/       VPXY y referencias nativas
  textures/diffuse/        Texturas y swatches
  textures/specular/       Mapas de brillo
  materials/source/       Propiedades originales, cuando están disponibles
  materials/compositors/  Recetas del compositor
  animations/             Biblioteca compartida o documentación de estados nativos
  catalog/                Definición y enlace de script
  variants/               Estados o variantes relacionados
```

No todos los objetos necesitan todas las subcarpetas. Un objeto estático no recibe clips ficticios. Los materiales MATD siguen incrustados en MODL/MLOD; sus propiedades se documentan aparte. Las bibliotecas de animación de un flujo permanecen juntas porque sincronizan Sims y props.

`object.json` identifica sus recursos por TGI y SHA-256, junto con sus scripts, swatches y dataset de procedencia. Las carpetas de assets usan enlaces al archivo existente, no copias que puedan desincronizarse.

## Fuentes frente a resultados generados

- **Editar código:** usa `modules/` y `ui/`.
- **Editar layouts de autoría:** usa `ui/<componente>/<menú>/layouts/source/` cuando exista. `layouts/packaged/` conserva el layout exacto del paquete verificado. Algunas ventanas se construyen desde C#.
- **Estudiar modelos y materiales:** usa las carpetas de cada objeto y sus recetas.
- **Generar assets nuevos:** usa los exportadores de `tools/` y una nueva etapa versionada. Los snapshots de `resources/generated/` conservan evidencia de las versiones verificadas; no se deben sobrescribir como fuentes nuevas.
- **Reproducir la entrega existente:** usa `project.py reproduce`, que exige los hashes exactos del snapshot 0.21.4.

## Por qué se conservan rutas antiguas

Los exportadores, pruebas y manifiestos históricos usan rutas fijas y huellas de procedencia. Por eso:

1. Los 140 archivos C# tienen su ubicación organizada y un enlace duro en la ruta `src/` anterior. Ambas rutas abren el mismo archivo.
2. Los layouts e imágenes de autoría mantienen enlaces equivalentes desde `assets/`.
3. Los datasets se agrupan en `resources/`, y las carpetas `local_ts3_*`, `local_ts2_ui` y `local_refs` anteriores redirigen a ellos.
4. `tools/` permanece en su ubicación física, porque varios exportadores calculan la raíz a partir de `__file__`.
5. Las referencias a D: que ya existían se conservan. Los enlaces adicionales y auditorías tienen su almacén propio en D:.

No compiles recursivamente todos los `.cs` del árbol: los enlaces de compatibilidad repetirían fuentes. `project.py compile` utiliza la lista y el compilador existentes. `project.py check` detecta fuentes nuevas sin registrar; `sync` crea su alias de compatibilidad sin copiar el contenido.

## Comprobaciones de la reorganización

Los informes están en `.project/`:

- `structure.json`: ubicación anterior y nueva de fuentes, UI y datasets; inventario de archivos protegidos.
- `migration_audit.json`: hashes de los archivos anteriores y del paquete instalado.
- `asset_views.json`: destinos de los enlaces de modelos, texturas y demás assets.
- `objects.json`: índice completo de objetos y variantes.
- `resource_lock.json`: orden, tamaño, TGI y hash de los 3130 recursos del paquete verificado.
- `build_equivalence.json`: compilación, comparación de IL y reproducción del paquete.
- `ui_assets.json`: consumidores y evidencia de uso de cada textura, atlas y layout de interfaz.
- `ui_organization_audit.json`: comprobación de los enlaces, recursos y código tras separar los assets de cada menú.

Los recursos de cada menú están documentados en el [índice de assets de UI](UI_ASSET_INDEX.md). `ui/shared` contiene únicamente arte usado por varios componentes y las fuentes comunes; `ui/clothing/shared` contiene controles comunes entre menús de ropa. La extracción completa de TS2 permanece en `resources/original/ts2_ui`, incluidos candidatos e imágenes sin uso actual.

El compilador C# 3.5 asigna un GUID nuevo a su tipo privado de datos estáticos en cada compilación. La comparación de IL normaliza exclusivamente ese identificador generado; compara el resto de instrucciones, constantes y datos sin cambios. El paquete reproducido conserva incluso la DLL original verificada y coincide byte por byte con la entrega instalada.

La organización no ejecuta TS3 ni modifica partidas. Las pruebas con límites nativos simulados se distinguen de la ejecución del juego.

## Herramienta de toldos 0.22.0

La cuadrícula y las transacciones viven en `modules/core/build_buy/AwningGrid.cs` y `AwningBuilder.cs`. La tabla de recursos por estilo está en `modules/shared/objects/awnings/scripts/AwningCatalog.cs`. Su interfaz tiene su propio componente `ui/awning_tool/`, con controlador, layouts y texturas exclusivas. Las piezas internas y los catálogos ocultos se agrupan en las revisiones 0.22.0 de cada estilo; no son productos nuevos de Comprar. [Uso, evidencia y límites](TOLDOS_0_22_0.md).
