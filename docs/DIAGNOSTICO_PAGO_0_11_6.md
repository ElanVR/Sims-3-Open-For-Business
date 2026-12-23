# Diagnóstico de pago — candidata 0.11.6

Esta versión restaura la pareja maestro/receptor de BuyWithRegister usada en 0.9.6 y conserva los recursos de animación aprobados. La terminación de la animación depende del controlador nativo. Los eventos de visibilidad del billete se registran sin convertirlos en una barrera adicional de cobro.

La candidata compiló contra TS3 y pasó las verificaciones fuera del juego. El pago y la apariencia necesitan validación dentro de TS3.

## Cómo probar

1. Reinicia TS3 y comprueba la notificación **0.11.6**.
2. Carga una partida de prueba, selecciona un Sim en el solar del negocio, abre la tienda y asigna un cajero. Incluye una prueba con empleado de otro hogar.
3. Abre la consola con **Ctrl + Mayús + C**, escribe **`ofbtest start 3`**, pulsa Enter y cierra la consola con Escape. Debe aparecer «Diagnóstico de pago activo».
4. Deja correr el juego a velocidad normal y observa tres compras: cobro, mercancía entregada, bolsa/pose liberada y siguiente cliente. Si alguien se atasca, ejecuta `ofbtest dump` inmediatamente.

| Código | Uso |
|---|---|
| `ofbtest start 3` | Observa tres pagos reales. Acepta cantidades de 1 a 10. |
| `ofbtest status` | Muestra estado y contadores. |
| `ofbtest dump` | Guarda inmediatamente la etapa y estado de todos los participantes. |
| `ofbtest stop` | Termina el diagnóstico y guarda el informe. |
| `ofbtest help` | Muestra ayuda. |

No hace falta testingcheatsenabled. Escribe un comando por línea. La herramienta observa las compras; tú sigues jugando normalmente.

El observador permanece activo tras un intento fallido para captar reintentos y otros clientes. Termina al completar el objetivo de pagos, al ejecutar stop o tras 240 minutos del reloj del juego. Un fallo registrado permanece en la clasificación final aunque otros pagos funcionen después.

## Enviar los informes

Si se atasca, ejecuta `ofbtest dump` y `ofbtest stop`; abre **Recoger_diagnostico.cmd** de esta versión y adjunta el ZIP cuya ruta muestra. Se guarda en `D:\TS3_Modding_Diagnostics\manual_0_11_6`.

Si TS3 crashea, abre la misma herramienta después del cierre. Recoge informes recientes del mod y registros xcpt, hasta 16 MiB. Los originales están en `D:\Sims 3 Saves\Los Sims 3`.

PASS acredita las compras observadas: un cobro, entrega y liberación. FAIL registra un intento fallido; INCONCLUSIVE indica evidencia insuficiente. CHECKOUT_STAGE conserva la etapa aunque el observador esté apagado. CHECKOUT_SCENE registra entrada, solicitudes nativas, retorno, anclaje y visibilidad del dinero. COMMIT registra mercancía y fondos. Los fallos visuales se consignan aparte: un PASS de compra necesita además tu observación de las animaciones para confirmar su apariencia.
