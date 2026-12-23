# Pago: diagnóstico dentro de TS3 — 0.11.1 candidata

## Evidencia de la versión instalada

La 0.11.0 **ha fallado dentro del juego**. Sus pruebas con dobles del motor no certifican el pago real.

- Christopher Jolina-Steel: los registros del 10/10/2026, 09:53:56 y 09:54:24, contienen `NullReferenceException` al construir `CheckoutScene`. No se alcanza el cobro. El desplazamiento del intérprete de TS3 no permite asignar con certeza esa excepción a una línea de C#.
- Victoria Andrews: un intento termina antes de la escena, al no alcanzar el cajero el estado nativo `Routed`.

Se corrigió una condición identificada en el código: nuestros bloqueos de socialización rechazaban incluso a la pareja reservada para pagar. `StartSync` nativo sigue consultando `IPreventSocialization` durante la espera previa aunque se omita el test social ordinario. Ahora se permite únicamente al cliente y cajero del intento vigente. Falta comprobar su efecto real sobre el fallo registrado de Victoria.

`StateMachineClient.Acquire` nativo puede devolver `null`. La escena comprueba la existencia real del recurso JAZZ y ese resultado antes de enlazar actores; registra cada enlace y entrada para localizar el fallo de Christopher. Esta protección no demuestra todavía cuál fue la referencia nula ni que el pago esté resuelto.

## Prueba reproducible en el motor real

1. Cerrar TS3 normalmente, instalar el paquete candidato y reiniciar el juego. El script de instalación comprueba que TS3 no siga activo y conserva el paquete anterior y la caché de scripts.
2. Abrir una copia de la partida o usar **Guardar como** con un nombre distinto, por ejemplo `OFB_Debug`. No sobrescribir la única partida de prueba.
3. Seleccionar al dueño u otro Sim situado en el solar del negocio. Abrir el negocio y tener un cajero y productos disponibles.
4. Abrir la consola con **Ctrl + Mayús + C** y ejecutar:

   ```text
   ofbtest start 3
   ```

5. Dejar el juego sin pausar y permitir que los clientes compren normalmente. El diagnóstico observa tres intentos nuevos de pago. No crea clientes, no fuerza compras ni altera los fondos.
6. Consultar el progreso con `ofbtest status`. `ofbtest stop` cierra el informe anticipadamente. La prueba termina automáticamente al fallar un intento, completar la cantidad solicitada o transcurrir 60 minutos del juego.

El informe aparece en un archivo `ScriptError_*.xml` de la carpeta de usuario de TS3, con raíz **OpenForBusinessRuntimeTest** y versión **0.11.1**. El agente puede leerlo directamente en la carpeta compartida; no es necesario controlar la pantalla ni subirlo.

```powershell
python work/ofb_port/tools/read_checkout_runtime.py
```

## Qué se comprueba

- Recursos JAZZ disponibles en el juego cargado; versión real del ensamblado.
- Interacciones actuales de ambos Sims, estados y destino de sincronización, motivos de salida y posiciones.
- Creación de accesorios, adquisición de SACS, enlace de cada actor, solicitud y retorno de cada fase, eventos del billete.
- Un único cobro real: débito del cliente, crédito al hogar del dueño, recibo completado y objetos originales transferidos a inventario personal o familiar del comprador.
- Finalización de ambas mitades: reservas y vínculos liberados, bolsa retirada y postura/controlador de bolsa desactivados.

**PASS** requiere todas las compras solicitadas cobradas y limpiadas. **FAIL** indica que un intento observado terminó sin cumplir esas condiciones. **INCONCLUSIVE** indica una prueba incompleta, ausencia de intentos, cambio de mundo o fallo del propio observador. Ninguna animación ni prueba externa produce por sí sola un PASS.

El observador está desactivado por defecto, limita el informe a 600 entradas y no guarda sus datos en la partida. Sus errores se contienen para que una comprobación no interrumpa un cobro. Un fallo del observador impide aprobar la prueba.

## Investigación sobre depuración

El código oficial de [NRaas DebugEnabler: RegisterCommands](https://raw.githubusercontent.com/Chain-Reaction/NRaas/master/NRaasDebugEnabler/DebugEnablerSpace/Interactions/RegisterCommands.cs) demuestra el uso de comandos del juego para inspeccionar interacciones y activar trazas. Algunas funciones del ejecutable dependen de su compilación y no se debe asumir que todos los comandos de depuración funcionan en una edición comercial.

La [prueba de menús de DebugEnabler](https://raw.githubusercontent.com/Chain-Reaction/NRaas/master/NRaasDebugEnabler/DebugEnablerSpace/Interactions/TestMenuInteractions.cs) comprueba disponibilidad de definiciones, pero no ejecuta por sí sola una compra entre dos Sims. Por eso este paquete registra el flujo real completo.

[Sims3MonoModder](https://github.com/sims3fiend/Sims3MonoModder) documenta un depurador **beta** con inspector de ensamblados, captura de excepciones y recarga de código. Requiere un cargador ASI y un módulo nativo. No está instalado ni es dependencia del mod. No se verificó un procedimiento fiable de puntos de interrupción con Visual Studio para este ejecutable de TS3.

## Alcance y estado

La candidata sólo cambia el script. Los otros **433 recursos** deben coincidir byte por byte con 0.11.0: mallas, texturas, CLIP, JAZZ, bolsa, reposición, UI y objetos. La comparación se realiza al releer el paquete final.

El registro de ErrorTrap también contiene eliminación de objetos fuera del mundo. No hay todavía evidencia que vincule esos IDs con el recibo concreto fallido; no se atribuye el atasco a ErrorTrap ni se ha cambiado el almacenamiento de mercancía sin esa comprobación.

**Estado: preparada para diagnóstico; pago real todavía no certificado.** Un PASS de tres compras cubre únicamente esos casos. Para validar el flujo se deben observar después compras consecutivas con cajero empleado ajeno al hogar, reintento tras una cancelación y guardar/cargar con una cesta pendiente.
