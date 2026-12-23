# Animaciones originales de TS2 → TS3: investigación y primera integración

Fecha: 9 de octubre de 2026. Versión experimental 0.9.4.

## Resultado que se puede probar

La bolsa de compras usa ahora **la postura original de TS2**, convertida al
esqueleto adulto de TS3. Su brazo derecho y sus dedos se adaptan a las
proporciones nativas. La bolsa se ancla usando la transformación del asa y de
la animación del objeto original. El modelo Pile no se modifica.

Se incorpora un CLIP, una máscara de brazo y un grafo Jazz con identificadores
privados. La locomoción, recoger, dejar en el suelo y salir de la postura siguen
usando las transiciones nativas de CarryTrash. Las ramas infantiles también
conservan sus animaciones nativas. No se reemplaza el grafo de EA ni se modifica
cómo otros objetos se llevan en las manos.

**Aún no se ha probado esta versión dentro del simulador.** La comparación
geométrica y las pruebas de archivos son externas al juego. No certifican las
mezclas durante caminar, pagar o recoger la bolsa.

## Qué se investigó

Se catalogaron recursos ANIM del juego base y de EP3 de la instalación local
de TS2. El lector pasó una auditoría de 158 recursos relacionados con compras,
ventas, caja y bolsas: 158 decodificados sin errores de estructura. Esto no
certifica la interpretación de todas sus curvas ni su reproducción visual.
Se extrajeron selectivamente cuatro animaciones de Sim y una del objeto,
los CRES del esqueleto y el RIG adulto actualizado de TS3. Los archivos conservan
su nombre original, ubicación, TGI y SHA256 en `research/animations`.

Los formatos son diferentes: TS2 usa ANIM con curvas de Euler, canales de
traslación, controladores IK y eventos. TS3 usa CLIP comprimido con pistas
identificadas por hashes, cuaterniones y un grafo Jazz. Renombrar o empaquetar un
ANIM como CLIP no convierte la animación.

También son diferentes las poses de referencia, los ejes y las jerarquías.
La conversión implementada calcula primero la pose global de TS2, transforma
sus ejes y reconstruye rotaciones locales sobre la jerarquía de TS3. Mantiene
las longitudes del esqueleto de destino. Esto evita brazos doblados por copiar
directamente las rotaciones locales de la pose T a la pose A.

TS3 tiene falanges adicionales: el giro distal se distribuye entre ellas y el
dedo anular adicional se aproxima con el dedo medio. Es una adaptación
anatómica, no una copia inexistente del quinto dedo en el recurso fuente.

## Pruebas realizadas

| Prueba | Resultado externo |
|---|---|
| Decodificación estricta | Cinco ANIM originales consumidos sin bytes pendientes; IK y eventos identificados |
| Mano de la postura estática | Desviación respecto a TS2 de 0,386 mm |
| Codo de la postura estática | Desviación de 3,375 mm por las proporciones de TS3 |
| Compresión y lectura independiente del CLIP | Error angular máximo de 0,020°; error acumulado de mano de 0,123 mm |
| Bolsa completa en coordenadas del mundo | Desviación máxima de 0,386 mm entre ambas reconstrucciones |
| Máscara | Solo brazo derecho; no sobrescribe piernas, cabeza, torso ni brazo izquierdo |
| Grafo Jazz | La comparación binaria limita los cambios al nombre privado, CLIP y máscara del estado de llevar |
| IK de piernas | Longitudes constantes; los objetivos alcanzables cumplen la restricción de contacto |

`verificacion_animaciones.json` contiene los resultados completos. El número de
aserciones incluye muestras por pista, hueso y fotograma; no representa ese
número de pruebas en partidas. El lector independiente también se contrastó
con dos CLIP originales de EA y con el lector de s3py.

La vista `Vistas_previas/Bolsa_TS2_TS3.png` utiliza los esqueletos y la geometría
reales. Es un dibujo diagnóstico y no una captura del juego.

## Prototipos de movimiento, aún fuera del paquete

Se generaron CLIP a 30 Hz y GIF de diagnóstico para:

* Venta básica aceptada, vendedor: 6 s, 181 muestras.
* Tomar un producto bajo: 2,7 s, 82 muestras.
* Inicio del pago, cliente: 0,833 s, 26 muestras.

Están en `build/animation_previews`. **No están activados ni incluidos en el
paquete del juego.** Se usan para comprobar el proceso de conversión.

Se detectó una discrepancia importante en las tangentes de curvas temporizadas:
la interpretación de punto fijo publicada produce grandes desviaciones entre
claves en los ejemplos estudiados. Una hipótesis de flotante de 16 bits y
derivadas por fotograma da resultados acotados, pero todavía necesita
contrastarse contra el motor original. El muestreador la marca explícitamente
como provisional. La postura de llevar la bolsa es constante y no depende de
esa hipótesis.

La cinemática inversa de una venta con dos Sims también necesita las posiciones
relativas y los objetivos de ambos actores. No se puede sustituir por IK de un
solo Sim y llamarlo equivalente. Esos objetivos se registran como pendientes.

## Qué falta para portar las secuencias completas

1. Confirmar la interpretación de tangentes temporizadas frente a TS2.
2. Resolver y sincronizar actor vendedor, cliente y producto/caja: distancia,
   orientación, altura de superficie y objetivos IK compartidos.
3. Convertir las expresiones faciales, mirada, sonidos y los eventos de mostrar,
   ocultar o transferir objetos. Los eventos SimAntics se leen como datos y no
   se ejecutan en TS3.
4. Construir estados Jazz para venta, compra, caja, reposición, abandono y giro
   del letrero, con entrada, bucle, salida, cancelación y recuperación.
5. Validar edades, formas corporales, caminar, colas, necesidades y guardar/cargar
   dentro de TS3. La prueba de un esqueleto adulto no cubre esos casos.

## Prueba de la versión 0.9.4

En una copia de la partida, observar un cliente con bolsa mientras camina,
espera y paga. El asa debe quedar entre los dedos, el brazo colgando y la bolsa
por debajo de la mano. Después de pagar debe recuperar la postura normal.
Observar también una bolsa abandonada y su recogida por un empleado. No hace
falta vender y volver a colocar la caja o los letreros.

Si hay un fallo, indicar si aparece al empezar a llevar, durante caminar,
durante pagar o al dejar/recoger. Una captura de perfil y cualquier ScriptError
permiten distinguir el anclaje del objeto de la mezcla de posturas.

## Reconstrucción reproducible

Desde la raíz del proyecto:

```powershell
python work/ofb_port/tools/animation_catalog.py
python work/ofb_port/tools/build_business_animations.py
python work/ofb_port/tools/build_customer_bags.py
python work/ofb_port/tools/test_animation_port.py
python work/ofb_port/tools/animation_preview.py
python work/ofb_port/compile.py
python work/ofb_port/tests/run_tests.py
python work/ofb_port/package_mod.py
python work/ofb_port/tools/verify_customer_package.py outputs/Abren_Negocios_TS3_0.9.4
```

Los binarios fuente extraídos selectivamente están en el proyecto local;
el ZIP de código no incluye archivos de instalación de los juegos. La
serialización utiliza s3py bajo GPL-3.0, con su código y licencia incluidos en
el ZIP; no se introduce Python ni s3py en la DLL del juego. La lectura CRES usa
gmdc_tools, previamente instalado en las herramientas del proyecto.

Se mantuvo la extracción selectiva: esta investigación añadió aproximadamente
8 MB de referencias, sin descomprimir los paquetes completos del juego.

## Fuentes técnicas consultadas

* [OpenTS2: lector ANIM](https://github.com/LazyDuchess/OpenTS2/blob/master/Assets/Scripts/OpenTS2/Files/Formats/DBPF/Scenegraph/Block/AnimResourceConstBlock.cs), revisión `bdabb07f4689ed91803a3d86dcbc8870b8832878`.
* [OpenTS2: rama de exportación con IK](https://github.com/LazyDuchess/OpenTS2/tree/bake_ik_animations), revisión `fd004db9b1ec1d8fe71c0cbb431e9c35340c404e`.
* [Especificación técnica ANIM](https://modthesims.info/wiki.php?title=ANIM). Contiene campos incompletos; se contrastó con los recursos originales.
* [s3py: CLIP y RIG](https://github.com/garthand/s3py).
* [SimPE: visor de animaciones](https://github.com/SimTactics/SimPE). Su interpolación lineal no basta para certificar las curvas del motor.
* [Investigación del autor sobre exportar IK de TS2](https://db.modthesims.info/t/showthread.php?page=1&t=684630).
