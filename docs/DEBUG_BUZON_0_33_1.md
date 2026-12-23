# OFBDEBUG del buzón — 0.33.1

Con `ofbdebug on`, un buzón situado en un solar con un negocio registrado con propietario muestra:

`OFBDEBUG → Añadir puntos de extras de negocio`

En inglés la etiqueta es exactamente `Add Business Perk Points`. La etiqueta, pregunta, validación y confirmación se traducen a los 23 idiomas, conservando la terminología de extras de TS2 cuando existe. Son mensajes de depuración nuevos, no cadenas originales atribuidas a TS2.

El diálogo nativo permite introducir una cantidad entera positiva. Se suma al saldo de puntos de extras del propietario registrado de ese negocio, que es donde el mod guarda los puntos ganados por rango. No se añaden al Sim que pulsa el buzón ni a un negocio elegido por la cámara o por el solar donde está el actor. Tampoco se conceden extras concretos, dinero, influencia o insignias.

La opción se oculta con debug apagado, sin negocio local o sin propietario al que asignar los puntos. El ID de propietario cero de los negocios públicos sin dueño no se utiliza como cuenta compartida de depuración. El negocio puede estar cerrado; no se exige abrirlo ni estar en su unidad doméstica para usar una herramienta de debug.

Cancelar no cambia el saldo. Cero, negativos, decimales, texto e importes que desbordan el entero se rechazan. Después de cerrar el diálogo se vuelve a comprobar el modo debug, generación del mundo, buzón, negocio y propietario. Se registra `DEBUG_ADD_BUSINESS_PERK_POINTS` con mundo, solar, propietario, cantidad y saldo resultante.

Los buzones existentes se enlazan al cargar; los colocados o enlazados después usan el mismo `Bootstrap.Bind`. El enlace elimina solo copias de esta definición y conserva las interacciones ajenas. La retirada del mod ya elimina sus definiciones de objetos nativos.

La candidata cambia la DLL y las 23 STBL; 5.070 recursos quedan idénticos a 0.33.0. Las fuentes de los extras e influencia de 0.33.0 permanecen intactas. Las pruebas específicas ejecutan el controlador y la búsqueda de negocio reales con un límite de UI controlable; incluyen cancelación, cambios durante el modal, desbordamiento y cuatro controles negativos. La apertura real del diálogo y la persistencia binaria de TS3 quedan pendientes de prueba en el juego.
