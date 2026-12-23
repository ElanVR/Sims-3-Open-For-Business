# Orientación de los probadores — candidata 0.15.5

## Problema encontrado

Los puntos originales de aproximación están delante de la cabina, pero su
orientación se convirtió usando la misma base que los huesos del modelo.
TS2 interpreta el frente de estos puntos en el eje +Y; TS3 usa +Z. Tras
convertir las coordenadas, copiar solamente el quaternion dejaba el frente
apuntando en sentido contrario. Ambos modelos tenían ese desfase de 180°.

La animación de entrar comienza con el cuerpo orientado hacia delante y
avanza aproximadamente 1,46 m. Con el Sim mirando hacia fuera, el movimiento
y los gestos se reproducían del lado contrario a la cortina, como en tu foto.

## Corrección

- Corregí los dos puntos de aproximación del probador colonial y del moderno,
  tanto en sus alias del rig de TS3 como en la tabla RSLT. Los puntos conservan
  exactamente sus posiciones originales; solo cambia su orientación y el
  enlace a su alias nativo.
- Después de llegar, la interacción confirma que el Sim mira hacia la cabina
  antes de iniciar la animación. También corrige el caso de un objeto colocado
  que conserve en memoria la orientación antigua.
- El punto de espera lateral usa la misma orientación de entrada.

## Verificación

65 suites locales. Las 218 comprobaciones del flujo incluyen ambos modelos,
las cuatro orientaciones del objeto, puntos antiguos orientados hacia fuera
y una ruta fallida que no debe cambiar la pose del Sim. La auditoría de los
objetos compara el frente serializado en el rig y RSLT con el frente original
de TS2 y comprueba que apunte hacia la cabina.

El paquete conserva 1.330 recursos. Solo cambian el script, dos rigs y dos
RSLT: los otros 1.325 son idénticos a 0.15.4. En los rigs solo se ajustan los
alias de aproximación; los huesos originales animados, meshes, texturas,
CLIPs y JAZZ se conservan. Las fuentes del pago, bolsas, reposición y
restaurante permanecen idénticas.

**No se ha ejecutado esta candidata dentro de TS3.** Falta confirmar la
orientación visual en tu partida. Estas pruebas no certifican por sí solas
el funcionamiento completo de los probadores.

## Prueba

Reinicia después de instalar. Prueba primero el probador que ya tienes
colocado: al acercarse, el Sim debe mirar hacia la cortina antes de entrar.
Comprueba también la entrada del segundo Sim de la pareja y la salida.

Si se sigue viendo al revés, envía una captura y ejecuta `ofbcloth dump` en
la consola (**Ctrl + Mayús + C**). Cierra la consola, deja avanzar unos
segundos y ejecuta `Recoger_diagnostico.cmd` de esta release. El ZIP se guarda
en `D:\TS3_Modding_Diagnostics\clothing_0_15_5`; incluye las direcciones antes
y después de corregir el acercamiento.
