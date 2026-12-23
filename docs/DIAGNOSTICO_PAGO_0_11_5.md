# Diagnóstico de pago — candidata 0.11.5

## Resultado de la 0.11.4

El ZIP 20261011_091000_649 registra un rechazo de inventario para Connor Mae-Frío (148), sin cobrarle. Después, el cliente 1227 llegó a Animate y TS3 crasheó tres segundos más tarde. El minidump registra una lectura inválida de 0x14; no identifica la llamada gestionada exacta. El diagnóstico se había detenido tras el rechazo de Connor, aunque las marcas generales de etapas sí sobrevivieron.

## Cambios

- La creación del billete y adquisición de SACS se ejecutan en Initialize, después de construir la escena y establecer su limpieza. El constructor sólo conserva los datos.
- Los eventos usan métodos y campos de la escena; se eliminan las capturas de variables del constructor.
- CHECKOUT_SCENE conserva marcas antes y después de la preparación y peticiones nativas aunque no haya diagnóstico activo.
- Se usa el inventario familiar nativo del comprador: sólo se inicializa el hogar si aún no se inicializó, se comprueba que el contenedor le pertenezca y se restaura su flag nativo de validación. Se conservan los límites y exclusiones de CanAdd. El informe de un rechazo detalla ambos inventarios.
- El diagnóstico permanece activo después del primer rechazo. Los pagos posteriores no borran los fallos ya observados.
- Los nombres con acentos se escriben como referencias XML para evitar que la codificación nativa los vuelva ilegibles.

Compilación y 32 verificaciones fuera de TS3 completadas, incluidas 324 comprobaciones del pago y 92 del flujo de mercancía. Las llamadas nativas de motor, rutas y animación fueron simuladas. La causa exacta del crash y la solución dentro del juego siguen pendientes de validación. Se conservan idénticos los otros 433 recursos del paquete: modelos, texturas, rigs, animaciones y UI.

## Cómo probar

1. Reinicia TS3 y confirma **0.11.5** en la notificación.
2. Carga la partida de prueba y selecciona un Sim en el solar del negocio. Abre el negocio y asigna un cajero.
3. Abre la consola con **Ctrl + Mayús + C**, ejecuta **`ofbtest start 3`** y cierra la consola con Escape. Debe aparecer «Diagnóstico de pago activo».
4. Deja correr el juego a velocidad normal. El diagnóstico observa hasta tres pagos realizados, 240 minutos del juego o `ofbtest stop`. Si algún intento falla, el resultado conserva FAIL aunque después haya compras completadas.

| Código | Uso |
|---|---|
| `ofbtest start 3` | Nueva observación. Acepta cantidades de 1 a 10. |
| `ofbtest status` | Contadores y estado actuales. |
| `ofbtest dump` | Informe inmediato: úsalo si se atasca. |
| `ofbtest stop` | Termina la observación y guarda el informe. |
| `ofbtest help` | Ayuda breve. |

No requiere testingcheatsenabled. Escribe un comando por línea.

## Qué enviarme

Si se atasca, ejecuta **`ofbtest dump`** y **`ofbtest stop`**. Abre **Recoger_diagnostico.cmd** incluido junto al paquete y adjunta el ZIP cuya ruta aparece. Conviene recopilar antes de cerrar normalmente el juego.

**Si TS3 crashea, abre igualmente Recoger_diagnostico.cmd después del cierre.** No hace falta reiniciarlo. Recoge hasta 300 informes recientes relacionados con el mod y cuatro archivos xcpt, con un máximo de 16 MiB. No controla el juego ni modifica partidas.

Los ZIP quedan en `D:\TS3_Modding_Diagnostics\manual_0_11_5`. Los originales están en `D:\Sims 3 Saves\Los Sims 3`.

PASS acredita sólo las compras observadas: un cobro por compra, mercancía transferida y actores/bolsa liberados. FAIL conserva un intento fallido. INCONCLUSIVE no acredita que el pago funcione.
