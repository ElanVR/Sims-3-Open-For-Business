# Cierre nativo: diagnóstico posterior a 0.30.2

## Evidencia confirmada

- El usuario confirma que la misma partida carga con la DLL y paquete exactos de 0.29.5.
- 0.30.0 fue la primera versión afectada; inicialmente no se había probado.
- 0.30.2 también cierra. El nuevo informe de 28/10/2026 16:24:18 repite ACCESS_VIOLATION, TS3W.exe 0x00e54cac, lectura 0x6e006900. EDX vuelve a ser 0x53013.
- Retirar CultureInfo.GetCultureInfo y la localización desde el constructor de BusinessData NO resuelve el cierre. No presentar esa hipótesis como causa confirmada.
- Se guardaron el TXT y MDMP en D:/TS3_Modding_Build/OFB/load_crash_0_30_3/evidence.

## Aislamiento nativo

A (instalada): conserva idénticos los 4143 recursos no STBL de 0.29.5, incluida su DLL. Solo sustituye las STBL por las 23 tablas de 0.30.0. El aviso sigue siendo 0.29.5 deliberadamente. Hash de paquete 9f92807dd7765dc5110fc05a4e44abde7738ca27b4872abb10a182be8d99986e. El usuario confirma que la misma partida carga correctamente. Por tanto las STBL por sí solas no reproducen el fallo.

B (carga confirmada por el usuario): fuentes congeladas de 0.30.2 con OFBLocalization reducido a devolver/formatear el texto de origen. Elimina consultas de StringTable, cachés, selección de cultura y fuentes por idioma. Compilación contra los assemblies del juego, en staging aislado. No cambia las fuentes canónicas ni el build normal; sustituye temporalmente la instalación tras cerrar TS3. Solo tiene sentido como diagnóstico según el resultado de A.

## Límites

Las 59 suites y las pruebas de IL de 0.30.2 no reprodujeron el fallo del runtime. No usarlas como certificación de carga. La 0.30.2 queda retirada como corrección válida. No se han modificado saves. El respaldo exacto de 0.29.5 continúa disponible. La prueba B también carga según el usuario; se sustituye OFBLocalization por claves numéricas en la candidata 0.30.3. Las siguientes pruebas exigen respuesta de carga real y TS3 cerrado antes de cada sustitución.
