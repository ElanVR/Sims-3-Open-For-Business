# Estado final de la candidata 0.19.0

19 de octubre de 2026.

Implementación compilada con bibliotecas reales TS3, 38 suites locales PASS, empaquetada e instalada con TS3 cerrado. Paquete: D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.0/Elanvr_OpenForBusiness_TS3.package. SHA256: 43936b7343eedf75ace0011525e11ccf6a728d3c56ea750d3527f3739771613e. Copia instalada verificada idéntica. No se ejecutó TS3 ni se modificaron partidas ni se ejecutó ofbuninstall en la partida real.

Incluye colección por hogar y pregunta persistente, UI de prendas sin CAS, acceso desde cómodas/Sim/probador/otros editores nativos, compra/entrega/reversión, sugerencia con decisión independiente, probador-espejo-segunda cabina-devolución, tarifas y dependiente comunitario sin propietario, precio/valor/reposición originales comprobados, necesidades y memorias de cabina, limpieza opcional ofbuninstall (status/world/all/help), diagnóstico. Tabla de adaptación y pruebas reales pendientes: docs/ROPA_ADQUIRIDA_Y_RETIRADA_0_19_0.md.

1616 recursos. 14 nuevos. 2 precios OBJD cambiados; todos los demás recursos anteriores excepto script se preservan (1599 idénticos). No se regeneraron meshes/rigs/animaciones aprobadas de caja, bolsa o restaurante.

Gate: tools/verify_clothing_0_19_0.py; builder: tools/build_clothing_0_19_0.py; preparado de precios: tools/prepare_clothing_0_19_0.py. Informes build/clothing_0_19_0_tests.json y stamp, copiados a la distribución. No modificar src/tests/assets después de la gate sin recompilar y volver a verificar.

La revisión automática bloqueó un comando combinado de copia y borrado de scriptCache. Se completó mediante un comando más seguro que solamente copia el paquete con verificación SHA y juego cerrado. La caché permanece intacta. Registro installation.json en la distribución.

Pendientes: validación en motor, ajustes según resultados reales y las diferencias de motor documentadas. No se afirma 1:1 completo: audio/facial, equivalencias de personalidad/STR/LTR/aspiración y algunos aspectos de autonomía/sociales y controles UI siguen adaptados. Mundos descargados no pueden inspeccionarse; limpieza requiere visitarlos.

---

# Notas históricas de preparación (la lista antigua de pendientes no representa el estado final)

# Implementación de ropa 0.19.0 — en curso

Solicitud: completar diferencias de AUDITORIA_ROPA_Y_PROBADORES_0_18_0; inventario opcional de prendas compartido por hogar, selección sin CAS desde cómodas y otros accesos, pregunta inicial persistente y truco de retirada completa del mod de la partida.

Base instalada: 0.18.0, SHA f156eb5aeb3590743cde0543cfac580e249808c26408e0b6507f9214cbe0450c. No controlar Windows/TS3 ni tocar partidas; el usuario hará pruebas. No delegar a agentes.

Trabajo autorizado: implementar, compilar, verificar, empaquetar. Instalación sólo con TS3 cerrado; no está autorizada la ejecución del truco destructivo en la partida del usuario.

Pendientes:

- [ ] Colección persistente por hogar: piezas/preset/categoría/edad/sexo; migración de atuendos actuales sin regalar catálogo completo; interior separado.
- [ ] Pregunta inicial: adquirido o CAS normal; conservar elección por partida.
- [ ] Selector gráfico de compra/prueba y armario; solamente colección en armario, catálogo en tienda; prendas combinables, sin cambiar identidad del Sim.
- [ ] Interceptar cómoda, Sim, probador y otros accesos nativos de planificar/cambiar ropa; restaurar originales en modo CAS/retirada.
- [ ] Entrega y reversión transaccionales de colección; regalos dentro del hogar; guardar/cargar y traslado de hogar/edad.
- [ ] Sugerir categoría con social original, rechazo/fidelidad/insignia, consideración libre y selección posterior.
- [ ] Prueba física integrada: probador, espejo, retorno y devolución; cancelaciones, varios probadores, infancia/embarazo.
- [ ] Compra comunitaria sin propietario y pago original de prendas.
- [ ] Costes de reposición, cotización total, valor según stock y catálogo EP3.
- [ ] Consecuencias románticas/reacciones coherentes, temporización/variaciones/activos pendientes viables.
- [ ] Truco de retirada: preflight, recuperar Sims/ropa/mercancía/autonomía, retirar objetos/interacciones/datos, detener servicios. Informar límites de mundos no cargados.
- [ ] Diagnóstico, pruebas de producción, compilación real, paquete con lectura de vuelta, documentación.

Herramientas: Python C:/Users/adaf2/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe. Build es junction a D:/TS3_Modding_Build/OFB/build; no borrar. Compilar con compile.py y local_refs. Ilspy: C:/Users/adaf2/Documents/Elanvr/2026-09-27/bien-necesito-que-implementes-l/work/ambitions/tools/ilspycmd.exe.

No afirmar validación dentro de TS3: sólo usuario puede ejecutarla. No marcar tareas completas sin evidencia.

## Código añadido (aún sin empaquetar / pruebas pendientes)

- Compila contra DLL reales de TS3; build/Elanvr_OpenForBusiness.dll es de desarrollo y todavía conserva AssemblyVersion 0.18.0.0. NO está instalado; paquete instalado 0.18.0 intacto.
- Nuevos: ClothingCollection (colección de CASPart/preset por hogar, importación, categorías/interior, composición con licencia, transacción), ClothingCollectionDialog (UI con imágenes originales de EP3 8C159251), ClothingAccess (captura/restauración de cómodas, solo Sim y ActorTrailer), ClothingFittingJourney (prueba completa espejo/segunda cabina/retorno), ClothingShoppingFlow, ClothingCommunity (registro interno público, NPC nativo creado en tarea, tarifas y caja existente), ModRemoval (truco ofbuninstall/estado/world, quiesce/cancelación/restauración de mercancía/limpieza/control de referencias).
- Herramientas: build_clothing_collection_ui.py produjo assets/Elanvr.OpenForBusiness.ClothingCollection.xml y local_ts3_clothing_collection/manifest.json; build_clothing_extensions_0_19_0.py produjo 10 recursos nuevos sin colisionar con 0.18: tres gráficas (Return/ReturnChild/Mirror), clips originales de espejo y clothesGet invertido para devolver. FNV de props corregido a ClipResource.create_key (no FNV64 directo); los recursos aprobados antiguos no se regeneran.
- Ropa adquirida: 1=colección, 2=CAS normal, 0=preguntar. SaveData incluye ClothingCollections, ClothingMemories y elección. Stage/Rollback aplica licencias y atuendos. OutfitLine ahora tiene Units, CollectionOnly, CollectionCategory, Garments, CollectionAdditions. SelectPurchase suma unidades de piezas.
- Suggest ya elige categoría antes del social; aplica CustomerAttention.Show para aceptación/fidelidad/insignia; selecciona ropa real sólo tras decisión. Viejo ClothingSuggestedPurchase retenido para cargar colas antiguas, sin compra forzada.
- Browse varía fases y puede encolar prueba como continuación conservando contexto; usa la elección autónoma Idle original como adaptación de probabilidad, NO se demostró un porcentaje TS2 específico de probador.
- Reposición: helper original §200/196/190/182/172/160 verificado por Lua EP3/EP9. Confirmación total y valor dinámico IHasCustomPrice; Cost override básico2500/prémium5000 (todavía falta parchear OBJD catalogo básico en empaquetado).
- Romance: retirado Cheer masivo contradictorio; deltas finales de necesidades BCON1001 30..39, recuerdos de resultado propios y eventos nativos existentes; STR/personalidad y sistema de aspiración siguen siendo adaptadores TS3, audio/facial/UV siguen pendientes de evaluar.
- Uninstall: consola sólo encola; tarea pone Ready=false conservando mundo Live para evitar nuevas escenas, espera salida; no borra datos si quedan acciones/mercancías; devuelve cestas reales sin regalar dinero y preserva nativos; destruye sólo clases de esta asamblea en namespaces propios; restaura accesos; Stop+Registry.Clear en final. Bloquea mundos extranjeros conocidos; world limpia mundo sin retirar configuración. NO se ejecutó el truco en la partida real.

## Próximo trabajo

1. Terminar diagnósticos versión0.19; reparar etiquetas/precios públicos (los nombres aún pueden mostrar §200 fijo), ingredientes de almacenaje pública e interacción de rechazo/restock.
2. Pruebas: la gate antigua verify_mixed_business_0_18_0 aborta en BootstrapTests porque sus dobles no conocen ClothingCollection/ClothingAccess/ClothingCommunity/ModRemoval. Log build/clothing_019_regression_initial.log. Adaptar dobles de frontera para modo CAS normal (no sustituir pruebas reales nuevas de biblioteca/retirada). Actualizar esperado de ClothingRulesTests de180.. a200.. con evidencia Lua, añadir tests edad/embarazo y necesidades.
3. Añadir pruebas de producción para colección/transacción/selector/sugerencia/comunidad/retirada; usar extracción de métodos reales como otros tests, y dobles sólo en límites nativos. Las suites de probadores necesitan incluir ClothingFittingJourney y ClothingExtensionInfo, IMirror y los nuevos gráficos/actores empaquetados. Las escenas y routing siguen sin probarse en motor.
4. Revisar robustez: salvar/cargar, cambios de mundo, permisos por categorías, UI en pantallas, fragmentos y prendas sin combinación, menú vanilla restaurado. Preservar shaders/cache/identidad. Chequeo de limpieza de contenidos con objetos nativos si inventario familiar no acepta: quizá colocarlos en mundo de forma segura.
5. Empaquetar0.19 sobre baseline0.18 inmutable; sólo recursos nuevos + parche de OBJD básico, no regenerar caja/bolsa/restaurante. Añadir y verificar claves/layout/recursos manifest de colección/extensiones. Gate y lectura independiente de paquete. Documentar adaptación de motor y límites reales, no afirmar pruebas TS3.
6. Comprobar TS3 cerrado sin control de Windows; instalar sólo si cerrado, conservar release0.18 como respaldo. No ejecutar desinstalación por usuario.
