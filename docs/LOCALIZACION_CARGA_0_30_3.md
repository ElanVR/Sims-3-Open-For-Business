# Localización y carga: candidata 0.30.3

## Aislamiento confirmado por el usuario

La misma partida carga con 0.29.5. La prueba A conserva exactamente esa DLL y todos sus recursos no textuales, con las STBL nuevas: carga. La prueba B conserva el código 0.30.2 pero sustituye OFBLocalization por texto de origen sin consultas nativas: también carga. Por tanto las tablas por sí solas y el resto del código nuevo no reproducen el cierre; el componente OFBLocalization anterior está implicado. Esto no identifica por sí solo una llamada individual como causa.

## Sustitución

OFBLocalization solo consulta StringTable.GetLocalizedString(ulong). Las 1023 grafías del catálogo (1021 mensajes y dos alias) usan claves generadas al construir; su árbol de comparaciones ordinales no necesita cachés, inicializadores estáticos, codificación UTF8, cálculo de hashes o culturas en ejecución. El motor escoge la STBL por idioma. Cada tabla añade una clave de marcador con su idioma para la selección de fuentes. Las traducciones existentes y sus claves permanecen idénticas.

El formato usa CultureInfo.InvariantCulture, la misma frontera de formato que cargó en la prueba B. No se vuelve a crear una cultura ni un NumberFormatInfo por idioma. Esto conserva las traducciones, pero no personaliza separadores numéricos por región.

## Verificación

49 962 comprobaciones del componente real con las 23 STBL y dos mutaciones rechazadas (eliminar la consulta y cambiar una clave). Las 1023 claves concuerdan con los hashes del catálogo. El IL confirma que no quedan GetLocale, la sobrecarga de cadenas, Encoding, culturas por nombre, NumberFormatInfo ni un inicializador estático en OFBLocalization. La compilación usa los assemblies reales del juego.

El paquete conserva idénticos los 4142 recursos ajenos a DLL/STBL; cambia la DLL y añade un marcador por cada una de las 23 STBL. La carga real de la candidata debe confirmarla el usuario; las pruebas locales no la certifican. La 0.30.2 original sigue retirada como corrección fallida. No se modifican saves.

## Resultado nativo

El usuario confirma que la misma partida carga correctamente con la 0.30.3 y la localización reactivada. Esto confirma la reparación del cierre de carga observado. No identifica una llamada individual del componente anterior como causa ni certifica la presentación de todas las interfaces en cada idioma.
