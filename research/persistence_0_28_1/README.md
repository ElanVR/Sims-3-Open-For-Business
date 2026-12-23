# Persistencia: contrato nativo y partida observada

## Hallazgo principal

`Sims3.SimIFace.PersistStatic.GameplayInitialize` enumera los assemblies cargados y **omite el assembly completo** cuando no declara `PersistableStaticAttribute`. Solo después enumera sus tipos/campos y registra los campos que declaran ese mismo atributo.

La 0.28.0 declara `[PersistableStatic]` en `Registry.sData`, pero carece de `[assembly:PersistableStatic]`. El campo, aunque correctamente marcado, nunca llega a `PersistStatic.sPersistList`. El atributo `Persistable` de `SaveData` permite serializar instancias alcanzables; no convierte por sí mismo esa instancia en raíz.

No se requiere `[Persistable]` en la clase estática `Registry`. El atributo de assembly y el atributo de campo son dos requisitos distintos. El nativo `PersistableStaticAttribute` permite `AttributeTargets.Assembly | AttributeTargets.Field`.

## Escritura y lectura reales

- `GameplayInitialize` adjunta `PersistStatic.Singleton` al grupo global mediante `LoadSaveManager.ObjectGroupCreated`.
- `PersistStaticFormatter.Write` escribe `sPersistList`.
- Cada `PersistVariable.Write` escribe el tipo que declara el campo, su nombre y su valor actual mediante `FieldInfo.GetValue(null)`.
- `PersistVariable.Read` resuelve el campo estático por tipo/nombre y hace `FieldInfo.SetValue(null, value)`. Reemplaza la raíz con la del guardado; no mezcla listas de partidas distintas.
- `ScriptCore.Persist.GetTypeByUnqualifiedName` busca el nombre completo del tipo en los assemblies cargados. El formato de tipos usa ese nombre, sin fijar `AssemblyVersion`.
- El motor puede cachear la lista de campos en la entrada de tuning `PersistStatic`. Una instalación nueva debe retirar el `scriptCache.package` anterior siguiendo el procedimiento de respaldo del proyecto.

## Guardar y salir

`Sims3.Gameplay.InWorldState.ExitToMainMenu` llama primero `OptionsModel.SaveGame(true)` y solo si tiene éxito llama `GameStates.TransitionToLeaveInWorld()`. `PromptedQuit` también termina la llamada a guardar antes de autorizar la salida. `LeaveInWorldState.Startup` solicita `TransitionToNotInWorld`, y `InWorldState.OnWorldQuit` abandona el estado de mundo.

Por ello, limpiar `Registry.sData` en el callback `OnWorldQuit` es coherente con el ciclo normal: el guardado anterior ya terminó, y el proceso debe liberar su estado antes de cargar otra partida. Eliminar esa limpieza retendría datos en memoria sin añadir la raíz al archivo guardado. Estos métodos gestionados permiten comprobar la secuencia de llamadas; no se ha ejecutado el motor nativo en esta auditoría.

## NPC comunitarios

Los fragmentos `Household.persistent_fields.cs`, `Household.Cleanup.cs` y `SimDescription.OnWorldLoadFinished.cs` están extraídos de las fuentes descompiladas locales con hashes en `native_household_fragments.json`.

- El hogar `Household.sNpcHousehold` es una raíz estática nativa persistente y conserva sus miembros.
- `Household.Cleanup` omite hogares especiales, incluido el hogar NPC, en la limpieza de hogares comunes inválidos.
- `SimDescription.OnWorldLoadFinished` elimina descripciones vivas sin hogar, o que no estén en la lista de miembros de su hogar. No exige `AssignedRole` ni `CreatedByService`.
- `ClothingCommunity.CreateWorker` añade la descripción a `Household.NpcHousehold` antes de retener el empleado. Estar sin rol nativo no implica por sí solo la eliminación al cargar.

La pérdida de la raíz del mod rompe la asociación `StaffData.SimId` con el negocio; el hecho de que la descripción nativa pueda sobrevivir no conserva esa asociación.

## Evidencia del archivo de partida

Se inspeccionó una copia extraída, sin editar el guardado original:

`D:/TS3_Modding_Build/OFB/persistence_0_28_1/save_evidence/Tienda de Ropa.sims3/0x6b981ed_0x1.bin`.

`inspect_script_table.py` reproduce el formato de tablas de `ScriptCore.PersistReader` y `PersistedClass`: versión 1280, firma OBJ S, 2668 clases y 305287 entradas de objetos. Cuenta instancias directas `ObjectInst` y comprueba el final exacto de la tabla de clases. El informe es `native_table_audit.json` junto a la copia extraída.

Hay una instancia directa de `BusinessData`, una de `BusinessSession`, once de `StaffData` y once de `WorkerHold`. No hay entradas de clase `Registry` ni `SaveData`. La auditoría adicional `saved_business_reference_audit.json` decodifica los valores escalares y referencias de esos registros y comprueba que `BusinessSession.Business` apunta exactamente a la instancia guardada de `BusinessData`.

Esto demuestra que parte de los datos del negocio sí quedó alcanzable a través de la situación nativa, y es coherente con la ausencia de la raíz estática del mod. **No demuestra que todos los negocios o todas las colecciones perdidas sean recuperables**: la tabla no contiene datos de una raíz que nunca se escribió, ni esta auditoría ejecuta la deserialización o la recuperación dentro de TS3.

## Trazabilidad

`native_evidence.json` registra los assemblies locales y sus hashes, los tipos descompilados y los hashes de sus fuentes. La producción no fue modificada por esta auditoría. Los archivos de evidencia quedan congelados al finalizar la investigación.
