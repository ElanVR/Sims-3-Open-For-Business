# Diagnóstico de pago — candidata 0.11.4

El crash de la 0.11.3 ocurrió antes de la animación, según la prueba del usuario. Se conservaron el registro nativo, el minidump y los informes recientes. El registro muestra una lectura inválida en TS3W; no identifica una línea del mod. La observación anterior había terminado antes del crash.

Esta candidata elimina referencias a variables locales entre esperas del simulador: la interacción conserva ahora su estado de limpieza en campos propios. La escena comprueba directamente su reserva y cesta. Los informes usan el escritor XML nativo, porque algunos de los anteriores estaban truncados o contenían basura. Se escribe una marca al entrar a cada etapa de pago y la observación puede durar 240 minutos del juego.

Compilación y 32 verificaciones fuera del juego completadas. La corrección del crash y el funcionamiento del pago requieren prueba en TS3. Se conservan idénticos los otros 433 recursos del paquete: modelos, texturas, rigs, animaciones y UI.

## Prueba en TS3

1. Reinicia TS3 y comprueba la notificación **0.11.4**.
2. Carga la partida de prueba, selecciona un Sim en el solar del negocio, abre el negocio y asigna un cajero.
3. Abre la consola con **Ctrl + Mayús + C**, escribe **`ofbtest start 3`**, pulsa Enter y cierra la consola con Escape. Debe aparecer «Diagnóstico de pago activo».
4. Deja correr el juego a velocidad normal. Observa tres compras. El diagnóstico termina tras los pagos, al registrar un fallo o después de 240 minutos del reloj del juego.

| Código | Uso |
|---|---|
| `ofbtest start 3` | Observa tres pagos reales. Acepta cantidades de 1 a 10. |
| `ofbtest status` | Muestra el estado y contadores. |
| `ofbtest dump` | Guarda inmediatamente el estado y etapas. Úsalo si se atasca. |
| `ofbtest stop` | Termina el diagnóstico y guarda el informe. |
| `ofbtest help` | Muestra ayuda. |

No hace falta activar testingcheatsenabled. Escribe un comando por línea. La herramienta observa las compras; no controla el juego ni crea un escenario automático.

## Informes

Si se atasca, ejecuta **`ofbtest dump`** y **`ofbtest stop`**. Luego abre **Recoger_diagnostico.cmd** junto al paquete, preferentemente antes de cerrar el juego, y adjunta el ZIP cuya ruta aparece.

**Si TS3 crashea, ejecuta igualmente Recoger_diagnostico.cmd después del cierre.** Incluye informes recientes del mod y archivos xcpt de crash, hasta 16 MiB. No necesitas reiniciar ni ejecutar comandos tras el crash. No modifica partidas.

El ZIP queda en `D:\TS3_Modding_Diagnostics\manual_0_11_4`. Los informes originales están en `D:\Sims 3 Saves\Los Sims 3`.

PASS acredita solamente las compras observadas: un cobro, entrega y liberación de los Sims. FAIL registra un intento fallido; INCONCLUSIVE significa que no se reunió evidencia suficiente. CHECKOUT_STAGE conserva la última etapa escrita incluso si no había observación activa. SCENE registra eventos reales de animación; COMMIT registra mercancía y dinero. No se inventan eventos para completar el pago.
