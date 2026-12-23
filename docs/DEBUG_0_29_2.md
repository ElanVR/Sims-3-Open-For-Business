# Diagnóstico unificado — candidata 0.29.2

Esta entrega reúne los comandos de diagnóstico del mod en **ofbdebug on** y **ofbdebug off**. El empaquetado cambia únicamente la DLL; los otros 4160 recursos de la 0.29.1 se conservan idénticos.

## Uso

1. Abre la consola con **Ctrl + Mayús + C** y escribe **ofbdebug on**.
2. Cierra la consola, reanuda la simulación y reproduce el problema. La activación se procesa en el siguiente mantenimiento del mod; la notificación muestra la ruta del archivo.
3. Escribe **ofbdebug off** para detener las trazas y cerrar el archivo.
4. Conserva el registro generado para revisarlo. Cerrar TS3 no elimina el archivo.

El juego crea un archivo **OFBDebug_Export_XXXXXXXX.xml** en la raíz de su carpeta de datos activa, junto a `Options.ini`, `Mods` y `Saves`. En esta instalación esa carpeta es `D:/Sims 3 Saves/Los Sims 3/`. Se puede copiar y leer como texto mientras TS3 continúa abierto. El documento XML recibe su cierre al usar `off` o salir del mundo; para analizarlo con un lector XML estricto, espera a ese cierre. Cada sesión de diagnóstico crea su archivo; repetir `ofbdebug on` mientras ya está activo mantiene el mismo registro. Después de apagarlo, activarlo de nuevo crea otro archivo. No sobrescribe el registro anterior ni usa el anillo de diez informes `ScriptError`.

Los comandos anteriores de diagnóstico dejan de registrarse en la consola. El modo está apagado de inicio; apagarlo también oculta las interacciones de depuración sobre Sims.

## Interacciones sobre Sims

Con el diagnóstico activo, al pulsar sobre un Sim aparece este menú:

```text
OFBDEBUG
  Añadir todas las insignias a este sim
    nivel bronce
    nivel plata
    nivel oro
  Forzar Convertir en Gerente
```

Las tres opciones de insignias actúan sobre el Sim pulsado y establecen las siete insignias en el nivel elegido, incluso si antes tenían un nivel superior. La opción de gerente se ofrece solo si el Sim es empleado vigente y aún no es gerente. Por ser una orden de depuración, permite forzar el rango sin los requisitos de insignias o solar comunitario de la promoción normal, conservando tarea, salario y hogar del empleado. Son acciones de prueba que cambian datos de la partida; al guardar, esos cambios se conservan.

## Retirada del mod

El antiguo comando de desinstalación también se retira de la consola. Su preparación sigue disponible en **Configuración → Preparar desinstalación** y en el selector general de negocios. Allí se puede revisar el estado, preparar el mundo actual o preparar la partida. Conserva la confirmación y las comprobaciones que protegen objetos nativos y referencias en otros mundos.

## Alcance del registro

El archivo reúne las trazas del propio mod y los errores del juego que este puede capturar en sus llamadas. Cada entrada identifica fecha y hora local, hora UTC, minutos simulados, secuencia de registro, sesión y fase o subsistema, para seguir las interacciones mientras se ejecutan. Los datos se escriben durante la ejecución y el archivo se cierra al apagar el diagnóstico o salir del mundo. El modo apagado no escribe trazas. Las instantáneas completas incluyen negocios, empleados y gerentes, visitas, colas y posturas de Sims, existencias, caja, restaurante, peluquería, probadores, prendas y estados nativos de los objetos. También se revisan el solar activo y los solares con percheros, probadores o sillones aunque no tengan un negocio registrado. Entre instantáneas se guardan los eventos y los cambios de estado observados; los informes no recortan las líneas enviadas al archivo ni normalizan los datos guardados.

El registro del mod no intercepta todos los subsistemas internos del motor de TS3 ni sustituye los informes nativos de bloqueo o de otros mods. Estos pueden existir por separado. Los registros de depuración de entregas antiguas que ya estén en disco se conservan.

## Verificación y entrega

La compilación y los informes se conservan en `D:/TS3_Modding_Build/OFB/debug_0_29_1/`. El gate exige las 59 suites generales y las pruebas específicas del registro, la consola y las interacciones de depuración, ligadas por SHA-256 a las fuentes empaquetadas.

La instalación comprueba que TS3 esté cerrado, guarda copia del paquete 0.29.1 y refresca la caché de scripts conservando una copia. No modifica archivos de partidas. La comprobación local no ejecuta la sesión nativa de TS3: queda por comprobar dentro del juego la creación del archivo, la visibilidad del menú y las acciones sobre Sims.

## Corrección de la consola

La 0.29.1 rechazaba argumentos booleanos del motor al convertirlos a texto True/False. La 0.29.2 reconoce bool directamente como on/off y conserva la validación estricta de argumentos. Las pruebas ejecutan el callback con bool reales para encender, crear el archivo, habilitar menú y apagar; los argumentos de texto siguen admitidos. La captura del usuario confirma que la 0.29.1 mostraba el mensaje de ayuda sin activar el diagnóstico. La comprobación real de esta corrección sigue pendiente.
