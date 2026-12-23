# Open For Business — port para Los Sims 3

Código, objetos, UI y herramientas del mod. La organización separa fuentes, recursos generados y evidencias de versiones anteriores.

Entrega actual: **0.36.2 candidata instalada**, [reconstrucción del flujo original del restaurante](docs/RESTAURANTE_FLUJO_ORIGINAL_0_36_2.md). Atención y plazo del camarero, recetas radiales, cancelación/reanudación sin forzar asiento ni perder deuda y saludo social nativo. 284 fuentes,7063 recursos;59 suites y299 comprobaciones dirigidas. Modelos,CLIP yJAZZ conservados. Validación nativa en TS3 pendiente.

## Dónde está cada cosa

```text
modules/
  core/           Registro, persistencia y lógica general de negocios
  retail/         Tiendas, caja, pago, reposición y expositores
  clothing/       Tiendas de ropa, percheros y probadores
  restaurant/     Recepción, cocina, servicio y facturación
  ticket_venues/  Electrón-Ticket y negocios por entrada
  services/       Fabricación y estilismo
  shared/         Clientes, empleados, insignias, bolsas y letreros
ui/               Controladores, layouts y texturas por interfaz
resources/        Originales, exports versionados y recursos del paquete
infrastructure/   Referencias del juego y datos de la organización
tools/            Exportadores y verificadores existentes
tests/            Pruebas existentes
docs/             Guías, índices e informes
research/         Investigación y evidencia del port
```

### Empezar a explorar

- [Índice de los 171 objetos y variantes](docs/OBJECT_INDEX.md).
- [Módulos por tipo de negocio](modules/README.md).
- [Interfaces](ui/README.md).
- [Guía de arquitectura y rutas de compatibilidad](docs/PROJECT_STRUCTURE.md).

Cada objeto tiene `object.json` y carpetas para sus scripts, modelos, texturas, materiales, animaciones y fuentes disponibles. Las variantes se agrupan bajo el objeto principal. Los scripts y las bibliotecas que sirven a varios objetos se mantienen compartidos y están enlazados desde sus guías.

Ejemplo: [caja registradora](modules/retail/objects/cash_register/README.md), [Just Shelves](modules/retail/objects/just_shelves/README.md), [podio](modules/restaurant/objects/host_stand/README.md), [probador](modules/clothing/objects/fitting_booth/README.md).

## Comandos

Desde esta carpeta, usando Python:

```powershell
python project.py status
python project.py check
python project.py compile
python project.py test --suite collection
python project.py test --suite all
python project.py reproduce
```

- `compile` compila la misma DLL mediante el compilador y las referencias existentes.
- `test` usa los verificadores actuales; el conjunto `all` contiene las 59 suites de regresión de la cadena existente.
- `reproduce` reconstruye **el snapshot verificado 0.21.4**, desde sus 3130 recursos bloqueados por hash. No es el empaquetador de una nueva versión con cambios de código.
- Para añadir una fuente C# nueva en `modules/` o `ui/`, ejecuta `python project.py sync` antes de compilar. Los nombres de archivo deben ser únicos durante la compatibilidad con los exportadores existentes.

Las nuevas entregas siguen usando los empaquetadores versionados de `tools/`. `package_mod.py` es histórico y conserva sus validaciones antiguas.

## Compatibilidad y verificación

Las rutas anteriores (`src`, `assets`, `local_ts3_*`, etc.) siguen funcionando mediante enlaces NTFS. Están ocultas en la vista normal de Explorer y en [el workspace de VS Code](OpenForBusiness.code-workspace) para evitar el desorden. No son copias separadas del código.

La organización conserva los nombres de clase, namespaces, identificadores de recursos y contenido de los assets. Los informes de `.project/` registran las rutas, hashes y comprobaciones de aquella reorganización sobre 0.21.4. La corrección funcional 0.21.5 tiene sus propios informes y paquete; no altera los snapshots anteriores.

El proyecto ya usa D: para la compilación y varios assets. El nuevo almacén de enlaces y auditorías está en `D:/TS3_Modding_Build/OFB/project_organization_0_21_4`. Conserva ese disco conectado para las operaciones que usan esos recursos.

## Auditar la corrección de orientación

`python tools/verify_orientation_0_21_5.py` comprueba los recursos y clips corregidos. `project.py audit` conserva la auditoría histórica de la reorganización sobre 0.21.4; no es el verificador de esta entrega funcional nueva.

## Materiales y transparencia 0.21.6

[Diagnóstico, alcance y verificaciones](docs/MATERIALES_0_21_6.md). La entrega añade un overlay de materiales y recetas de alfa sobre la orientación aprobada 0.21.5. El verificador de estructura sigue siendo `project.py check`. Las auditorías de versiones anteriores conservan su alcance histórico.

## Catálogo y renderizado 0.21.7

[Conjuntos de material nativos, colores y colocación contigua](docs/CATALOGO_RENDER_0_21_7.md). Los informes de esta candidata distinguen la auditoría de recursos de la prueba visual pendiente en TS3.
