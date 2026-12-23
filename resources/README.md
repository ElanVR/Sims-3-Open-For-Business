# Recursos

- `original/`: recursos originales exportados de TS2.
- `generated/`: snapshots versionados de los exportadores; incluyen mallas, rig, texturas, materiales y clips.
- `generated/overlays/`: correcciones que sustituyen recursos de etapas anteriores al empaquetar.
- `packaged/0.21.4/`: 24 recursos del paquete verificado sin archivo independiente previo, incluidos datos generados durante el empaquetado.
- `archive/`: resultados históricos conservados.

Las carpetas de cada objeto enlazan los recursos que coinciden con el paquete actual, no una versión antigua seleccionada solo por su nombre. El inventario completo, con TGI y SHA-256, está en `.project/resource_lock.json`. Los snapshots no son fuentes nuevas de autoría; conserva su evidencia y genera una etapa nueva cuando exportes cambios.
