# Subir Open For Business TS3 a GitHub

Esta carpeta (`work/ofb_port`) ya es un repositorio Git propio, con rama `main`. Todavía no tiene ningún commit ni repositorio remoto.

## Qué se sube y qué no

Se suben unos 24 800 archivos, que ocupan unos 1,6 GB. Ninguno pasa de 34 MB, muy por debajo del límite de GitHub de 100 MB por archivo. Incluye el código C#, las herramientas, las pruebas, la documentación, las interfaces y los recursos del mod.

**No se suben** (lo decide `.gitignore`, que se genera con `python tools/write_gitignore.py`):

| Excluido | Motivo |
|---|---|
| 1284 junctions y enlaces | Son alias locales (`local_ts3_*`, `local_refs`, `build`) y vistas de carpetas de compilación en `D:`. `.project/links.json` los recuerda. |
| `infrastructure/references/ts3/` | DLL del juego (EA), necesarias para compilar |
| `resources/original/` | Originales de TS2 y TS3 extraídos de los juegos |
| `research/reference/`, `research/*.cs` y `research/ts2_ui/` | Código del juego descompilado y herramientas de terceros |
| `tools/ilspy/` | ILSpy: se vuelve a descargar |
| Archivos `.package`, `.sims3`, `.7z` y `.zip`; carpetas `outputs/`, `previews/` y `__pycache__/` | Compilaciones, partidas y resultados locales |
| `FOR REAL HUMAN USE ONLY/` y `*.code-workspace` | Archivos personales y del editor |

> **Repositorio privado o público.** Por defecto se excluye el contenido de EA que se puede separar sin romper el mod. Aun así, `resources/generated/` y `modules/` contienen texturas (`.dds`), animaciones (`.clip`) y modelos derivados del juego. Para un repositorio **público** habría que revisarlos antes. Con un repositorio **privado** no hace falta.

## Subirlo por primera vez

Desde esta carpeta:

```powershell
python tools/write_gitignore.py
```

```powershell
python tools/link_manifest.py save
```

```powershell
git add .
```

```powershell
git commit -m "Open For Business TS3 0.40.2"
```

Crea un repositorio vacío en GitHub (sin README ni licencia) y luego:

```powershell
git remote add origin https://github.com/<usuario>/<repositorio>.git
```

```powershell
git push -u origin main
```

Antes de cada subida, vuelve a ejecutar los dos primeros comandos: actualizan la lista de enlaces si se han añadido nuevos.

## Restaurarlo en otro ordenador

1. `git clone` del repositorio.
2. Copia en `infrastructure/references/ts3/` las DLL del juego que se usan para compilar: `mscorlib`, `ScriptCore`, `SimIFace`, `Sims3GameplayObjects`, `Sims3GameplaySystems`, `Sims3Metadata`, `Sims3StoreObjects`, `System`, `System.Xml`, `UI` y `0CAE1C361E05B2B3`. Se extraen de los paquetes de script de TS3, o se copian desde este ordenador.
3. Recupera los enlaces: `python tools/link_manifest.py restore`.
   - Vuelve a crear las junctions cuyo destino existe en ese ordenador.
   - Vuelve a enlazar las copias de compatibilidad, como `src/*.cs` con `modules/` y `ui/`, para que editar una edite también la otra.
4. Comprueba con `python project.py check` y `python compile.py`.

## Notas

- La carpeta está dentro de OneDrive. Git funciona, pero conviene no sincronizar a la vez desde dos equipos mientras se trabaja.
- `.gitattributes` marca como binarios los formatos del juego, para que Git no altere sus finales de línea.
- Unos 460 archivos de documentación y herramientas contienen rutas locales con el nombre de usuario de Windows (`C:/Users/...`). En un repositorio privado no es un problema.
