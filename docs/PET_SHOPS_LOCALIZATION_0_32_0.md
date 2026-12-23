# Textos de las vitrinas de mascotas 0.32.0

Las traducciones de las vitrinas y sus acciones proceden de los recursos originales instalados de TS2 Pets, conservados en `D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/research/original/pet_original_strings.json`. El manifiesto registra el TGI, índice y SHA-256 de cada fuente. Se usan las 22 traducciones originales compatibles con los idiomas de TS3; el griego se redacta como adaptación explícita porque no tiene una tabla original correspondiente.

La primera integración añadió 29 mensajes privados y seis claves de catálogo. La extensión `tools/extend_pet_actions_localization_0320.py` añade exclusivamente dos acciones de la tabla `54544173:7F9EACC0:0000000000000001`: índice 5, «Ajustar precio para este tipo de artículo», e índice 6, «Mostrar objeto». Las celdas originales se conservan literalmente en cada idioma. Las dos celdas griegas son adaptaciones documentadas, no traducciones atribuidas a TS2.

El resultado contiene 31 mensajes nuevos y 37 entradas adicionales por STBL en los 23 idiomas. La extensión conserva los 1061 mensajes existentes antes de esas dos acciones y las 31 188 celdas de las tablas ya preparadas. También mantiene las 1321 entradas de cada tabla de la 0.31.4.

El árbol de claves numéricas se regenera con el generador seguro de la 0.30.3. Sus métodos anteriores a `Key(string source)` deben seguir idénticos; no se restaura la búsqueda textual que causaba el cierre durante la carga. La copia anterior a la extensión queda en `baseline/localization_actions_before`, separada del baseline original de la entrega.

`tools/verify_pet_localization_0320.py` verifica los 23 STBL, las 88 celdas originales de nombres/descripciones de catálogo, las 44 celdas originales de estas acciones, las claves del código de mascotas y el formateador compilado. Su resultado no demuestra la representación de fuentes ni la entrada de texto dentro del juego.
