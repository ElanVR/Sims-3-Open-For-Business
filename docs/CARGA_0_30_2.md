# Reparación de carga 0.30.2

El usuario identifica 0.29.5 como última versión funcional; 0.30.0 nunca llegó a probarse antes de instalar 0.30.1. La instalación encontrada al preparar esta entrega ya contiene la 0.29.5, hash ebe68081794d4941ec0c944926945a0d8c5e7f9bc06c0334489bf40dab399bfb.

Los cierres del 28/10/2026 quedan conservados en D:/TS3_Modding_Build/OFB/load_crash_0_30_2/evidence. Dos informes recientes coinciden en ACCESS_VIOLATION leyendo 0x6e006900 desde TS3W.exe 0x00e54cac. Esto no identifica por sí solo una función gestionada del mod.

## Cambios

- Se retira CultureInfo.GetCultureInfo de la frontera de localización. El mscorlib del juego deriva esta llamada hacia construct_internal_locale_from_name (InternalCall). La implementación de escritorio usada por las pruebas no ejecuta esa frontera del motor. Se usa NumberFormatInfo derivado del formato invariante para puntuación numérica; STBL sigue escogiendo el idioma.
- BusinessData vuelve a tener el inicializador literal de Name de 0.29.5; su constructor ya no consulta servicios de idioma. Los flujos de creación establecen el nombre del jugador o comunitario después.
- Versión 0.30.2. Se conservan los efectos de retail de 0.30.1.

## Comprobación y límites

Compilación contra los assemblies reales, 59 suites, 138 comprobaciones de localización y control del IL compilado. La DLL 0.30.0 sirve de control negativo: contiene la llamada de cultura y la consulta de localización desde el constructor; la nueva DLL no contiene esas rutas. El paquete conserva idénticos los otros 4165 recursos de 0.30.1, incluyendo las 23 STBL.

La causa nativa sigue siendo una hipótesis hasta comprobar la carga real. Ninguna prueba gestionada certifica que TS3 pueda abrir la partida. No se modifica ninguna save. El instalador requiere TS3 cerrado, conserva la 0.29.5 encontrada y mueve solamente la caché de scripts generada.
