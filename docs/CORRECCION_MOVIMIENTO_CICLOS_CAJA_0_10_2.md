# Movimiento, ciclos y material de la caja — 0.10.2

## Evidencia

Se revisaron fotogramas de `Video-3.avi`, `Video-5.avi` y `Video-6.avi`. El cobro muestra un alcance exagerado sobre la caja y el cliente esperando; la reposición repite accesorios sin completar el artículo. Los registros de 0.10.1 muestran los eventos de inicio 103 y 101, pero faltan 102 y 104 al terminar. Otro registro de NRaas contiene `ExecutionEngineException` en `Checkout.Run`, dentro de `endfinally`, después de un fallo de ruta por portal bloqueado.

La apariencia exterior comprobada en 0.10.1 no bastaba para certificar el material dentro del juego: el renderizador de diagnóstico repetía las coordenadas de textura, ocultando el problema de empaquetado. Esta revisión adapta esas coordenadas explícitamente.

## Cambios aplicados

### Movimiento corporal

Los controles de mano de TS2 estaban evaluándose bajo `root_trans`. Esto volvía a aplicar la altura y rotación del cuerpo a posiciones expresadas respecto al modelo. Se conserva la transformación de enlace y se reubican ambos controles bajo la raíz del modelo antes de evaluar ANIM, siguiendo `SetupAnimationRig` del [código de OpenTS2](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Components/SimCharacterComponent.cs).

También se lee el controlador adicional `Rotation2` y la influencia posicional `ContactIk`. En una muestra del cajero, la meta TS3 pasa de aproximadamente `(0.145, 1.392, 1.371)` m a `(-0.161, 1.255, 0.394)` m. La conversión anterior dejaba unos 61.7 cm entre la mano y su meta; el cálculo corregido alcanza la meta en la prueba numérica. Se regeneraron todos los CLIP comerciales para evitar reutilizar archivos de la conversión anterior.

La comparación `Vistas_previas/Movimiento_caja_y_reposicion.png` usa las poses TS2 y las pistas TS3 leídas de nuevo desde los CLIP. Muestra tres momentos de procesamiento, pago y anotación. Es una proyección externa del esqueleto; no verifica la mezcla con otras animaciones ni los contactos en TS3.

### Finalización de cobro y reposición

Se compararon los controladores y grafos nativos de TS3 de `LitterBox` y `EnhanceFood`. Los accesorios se vinculan con `SetActor` y sus pistas se ejecutan desde el estado solicitado para el Sim. Se retiraron las solicitudes independientes de estados para caja, dinero, bolígrafo y portapapeles.

Los estados sincronizados se reservan para el cobro con dos Sims. La reposición tiene un Sim y accesorios, y deja de solicitar sincronización bilateral. Las pistas de objetos tienen `BaseClipIsObjectOnly`; las fases finitas de inicio, dinero y final no permiten la interrupción usada para los bucles. Se conservan las transiciones dirigidas y los eventos originales.

El cobro exige 201, 202, 301 y 302; la reposición exige 101, 102, 103 y 104. Los eventos finales originales de reposición están dentro de la duración del CLIP y se leen correctamente en el paquete. La finalización real del controlador todavía necesita prueba en TS3.

La recuperación de la bolsa después de un cobro fallido se agenda en una tarea separada del simulador. Así no se ejecuta una llamada SACS que necesita ceder el hilo dentro del bloque CLR `finally`, donde se produjo el error registrado. Antes de actuar, la tarea comprueba que el mundo, el Sim y la cesta continúen vigentes.

### Material de la caja

La textura original de la caja tiene UV fuera de 0–1. Se crea un atlas de 4 × 2 repeticiones a partir del DDS original, preservando los píxeles comprimidos, y se transforman las UV de forma lineal. Los dos niveles de geometría usan la escala de empaquetado nativa y coordenadas dentro de 0–1. No se aplica módulo por vértice, lo que cortaría la interpolación de los triángulos.

Se conservan los coeficientes del material original: difuso 0.8, especular 0.21 y potencia especular 2.8. Se retira el sesgo Fresnel heredado y se asigna identidad privada al material. El atlas tiene once niveles mip; se comprobaron 699 051 píxeles frente a las repeticiones originales. `Vistas_previas/Caja_y_portapapeles.png` es un render externo de los recursos convertidos. La parte posterior gris también existe en el modelo de TS2; conviene observar igualmente el lado del teclado en la prueba del juego.

Los seis recursos de transporte de bolsa aprobados en 0.9.6 se conservan idénticos. Se comprueba su igualdad binaria antes de instalar.

## Comprobaciones y límites

- Compilación con las bibliotecas locales de TS3 1.67 y 28 suites de código aprobadas.
- 652 comprobaciones específicas de controles de mano, con 185 muestras originales.
- 16 827 comprobaciones de geometría, material, rig, 76 CLIP, seis grafos y 33 eventos originales.
- 16 502 comprobaciones de regresión del agarre, pistas de objeto y transformación de bolsa.
- Lectura independiente del paquete final, clases de objeto, fábricas y contenido binario.

Estas pruebas no ejecutan el motor del juego. La interpolación temporal de ANIM y la relación exacta de `WeightIk` con `ContactIk` siguen siendo provisionales. La influencia de orientación existente se conserva por separado. Los canales faciales y sonidos originales aún no están porteados. Esta corrección no certifica un port completo 1:1.

## Prueba dentro del juego

1. Reinicia TS3 con 0.10.2 y vende/vuelve a colocar **Caja registradora — Abren Negocios** sobre una encimera para cargar los recursos actuales.
2. Observa ambos lados de la caja y prueba una compra con un adulto y otra con un niño. Comprueba los movimientos del cliente y cajero, billetes y cajón, el cobro, la retirada de bolsa y la liberación del brazo.
3. Repón un producto: el portapapeles y bolígrafo deben retirarse al final y el artículo debe reaparecer en su ubicación guardada.
4. Si falla, conserva el nuevo ScriptError y el vídeo del caso. El registro permite comprobar los eventos de esta revisión.
