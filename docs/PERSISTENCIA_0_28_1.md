# Guardado de negocios — 0.28.1

## Causa

El campo `Registry.sData` tenía `[PersistableStatic]`, pero la DLL carecía de
`[assembly:PersistableStatic]`. El método nativo `PersistStatic.GameplayInitialize`
primero filtra las DLL por ese atributo y después busca sus campos persistentes.
Por tanto, el registro global no entraba en el guardado. Marcar solamente sus
clases con `[Persistable]` no registra esa raíz.

En la siguiente carga, `Market.Recover` encontraba sesiones que conservaban un
`BusinessData`, pero lo descartaba porque no figuraba en el registro vacío.
La salida de la sesión liberaba los puestos e interacciones de sus empleados.

La inspección de solo lectura de `Tienda de Ropa.sims3` encontró una instancia de
`BusinessData`, una de `BusinessSession`, once de `StaffData` y once de
`WorkerHold`, sin `SaveData` ni `Registry` en la tabla de clases del flujo guardado.
Esto demuestra referencias parciales conservadas, no una recuperación completa
ya ejecutada dentro de TS3.

## Corrección

- La DLL declara el atributo de persistencia en el ensamblado y conserva el nombre,
  tipo y atributo de `Registry.sData`. Los guardados nuevos incluyen su grafo:
  negocios, mercancía, empleados, cuentas, fidelidad, insignias, ropa y preferencias.
- La carga conserva el negocio completo de una sesión antigua cuando coinciden
  su mundo, solar y propiedad original. En negocios públicos también exige el
  hogar NPC y un solar comunitario sin dueño. No sustituye registros existentes.
- Se recuperan las referencias de mercancía conservadas directamente por las
  visitas de esa sesión, con validación de solar y sin duplicar expositores.
  Recibos y depósitos conservan sus valores; la migración no cobra ni reembolsa.
- Los controladores existentes recuperan las sesiones y reasignan el trabajo a
  los empleados guardados. No se sustituye un NPC válido para cada recarga.
- Los registros de arranque muestran el número de negocios encontrados antes
  y después de recuperar las sesiones.

Los datos que las versiones anteriores nunca guardaron y que ninguna sesión u
objeto conserve no pueden reconstruirse con certeza. Un negocio cerrado sin
sesión guardada puede necesitar registrarse nuevamente. La corrección evita
que vuelva a perderse después de guardar con esta versión.

## Verificación y alcance

La evidencia queda en `D:/TS3_Modding_Build/OFB/persistence_0_28_1/`:

- `baseline/`: paquete 0.28.0, fuentes y verificaciones previas congelados.
- `original_logs/`: registros originales preservados.
- `save_evidence/`: recursos leídos de las partidas, sus hashes y auditoría de
  tablas nativas. Las partidas originales no se modifican.
- Las pruebas nuevas contrastan el escaneo nativo de raíces, una escritura y
  lectura en procesos separados, y la recuperación de sesiones con controles
  negativos sobre el comportamiento anterior.
- Se ejecutan las 59 suites anteriores. El empaquetado compara todos los recursos:
  únicamente cambia la DLL; los otros 4091 recursos de la 0.28.0 son idénticos.

Las pruebas de procesos y recuperación usan límites nativos simulados; no
ejecutan el serializador, los roles ni las rutas del motor de TS3. El ciclo real
de guardar, cerrar y recargar requiere comprobarse dentro del juego.

La instalación conserva un respaldo de la 0.28.0 y de la caché de scripts si existe.
No edita las partidas ni sus copias de seguridad.
