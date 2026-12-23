# Restaurante 0.17.1 — corrección de bandeja y campana

## Qué mostró tu diagnóstico

ZIP: `D:\TS3_Modding_Diagnostics\restaurant_0_17_0\20261015_195837_586.zip`.

La recepción, elección de comida, acompañamiento, asiento y toma de pedidos avanzaron. El diagnóstico contó 67 negativas nativas y cero visitas pagadas y limpiadas. La parte reciente conservada muestra cancelaciones repetidas de `PrepareBatch`, con bandeja creada, sin preparar ni servir comida. El usuario confirmó que el chef sólo se acercaba y se cancelaba. El resultado INCONCLUSIVE no equivale a un servicio correcto.

Se encontró un defecto reproducible en los cinco proxies de accesorios de 0.17.0: se añadía una referencia interna en orden ITG a una tabla VPXY que la lee como TGI. El recurso privado de ranuras no era accesible; además quedaba activo el RSLT del objeto base. En la bandeja esto impide resolver la ranura propia de la campana. La prueba nueva reproduce el defecto directamente desde el package anterior y verifica el enlace reparado.

## Correcciones

- Los cinco accesorios enlazan ahora su propio RSLT mediante la entrada nativa activa. Se conservan modelos, rigs, texturas y clips.
- Si una campana ya creada quedó sin unir por un fallo anterior, el siguiente intento vuelve a unir ese mismo objeto. No se omite por el mero hecho de que exista.
- Se comprueba la relación real bandeja/campana y bandeja/cocina antes de darla por válida. Se evita repetir una unión ya existente: el bool nativo de ParentToSlot no considera SuccessAlreadyAttached como éxito.
- Los fallos registran el código nativo de colocación y la etapa de preparación. Se conserva una lista separada de causas, deduplicada y limitada, antes de los eventos recientes para que los reintentos no borren la evidencia.

El cambio sustituye el script y cinco VPXY. Los 164 clips de restaurante y los recursos de caja, bolsa, reposición y probadores permanecen idénticos. El package anterior se reutiliza como respaldo sin duplicarlo. No se modifican partidas.

## Prueba

La candidata requiere reiniciar TS3 para cargar el script y los enlaces nuevos. Usa una copia de la partida y abre el restaurante con chef, recepcionista y camarero asignados. Prueba una visita nueva, primero con un comensal.

1. Ctrl + Mayús + C → `ofbdine start 3` → Enter; cierra la consola.
2. Comprueba que el chef pasa de acercarse a cocinar, queda la bandeja preparada y el camarero la recoge, sirve y permite comer.
3. Si vuelve a cancelarse, ejecuta `ofbdine dump` antes de terminar la prueba. Ejecuta `Recoger_diagnostico.cmd` del release 0.17.1: genera el ZIP en `D:\TS3_Modding_Diagnostics\restaurant_0_17_1`.
4. `ofbdine status` muestra el estado y `ofbdine stop` termina la observación.

No hace falta vender ni recolocar el podio o la cocina por esta corrección: el cambio afecta los accesorios creados durante el servicio. La partida debe recargarse para que el motor lea los recursos nuevos.

## Alcance de la verificación

La compilación usa las bibliotecas reales de TS3. Las pruebas locales validan las referencias serializadas, reproducen la regresión de 0.17.0, ejecutan la recuperación de la campana y comprueban la conservación de causas en el diagnóstico. No ejecutan el simulador; que esta candidata complete el servicio dentro de TS3 todavía debe confirmarse. Siguen pendientes los canales faciales y de audio y demás límites del port documentados en 0.17.0.
