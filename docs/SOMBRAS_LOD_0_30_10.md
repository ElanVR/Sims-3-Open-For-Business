# Sombras durante la carga y selección de LOD — 0.30.10

## Observación del usuario y diagnóstico

El usuario informa que la sombra aparece aproximadamente medio segundo antes de que termine de cargar el objeto. Esto invalida considerar resuelto el render de la 0.30.9 a partir de sus pruebas de archivos.

La revisión del paquete instalado confirma que los 245 modelos opacos contienen ambos LOD de sombra, 0x10000 y 0x10001; todos resuelven a recursos presentes, y el MLOD visible de mayor detalle también tiene grupos ShadowCaster. No se omitió la malla de mayor detalle.

Se encontraron dos problemas de integración:

1. Se copiaron a los LOD solares los intervalos de distancia de las mallas visibles. La comparación con 56 MODL nativos y sus 80 entradas solares muestra `float.MaxValue` en **ambos** extremos. Son los valores nativos que permiten al motor seleccionar estas sombras; no se deben inventar los límites a partir del catálogo visible.
2. Permanecían 22 llamadas de desactivación en clases de objetos físicos al iniciar o actualizar sus modelos. La 0.30.9 las conservó bajo la hipótesis de que afectaban únicamente al decal vacío del donante. La nueva entrega restaura el estado de activación nativo y lo reafirma después de los tres reemplazos de modelo que no tenían llamada posterior: toldos, pantalla del Electrón-Ticket y bolsas.

La evidencia identifica diferencias concretas con los recursos y el ciclo nativos. Las pruebas locales no establecen por separado qué parte causa la desaparición observada dentro del motor C++; la comprobación final corresponde a TS3.

## Cambios y preservación

- 245 MODL: únicamente los cuatro valores flotantes de selección solar. Se conservan referencias, distancias de las mallas visibles y todos los demás bytes.
- 490 MLOD solares y 245 MLOD visibles de detalle alto: intactos respecto a 0.30.9. No se regeneran orientación, geometría ni siluetas.
- 14 fuentes: cambio de versión, activación de sombras en objetos físicos y tres activaciones posteriores al reemplazo de modelo. El IL real de la DLL contiene 25 llamadas de activación y ninguna desactivación en los objetos físicos. Las dos desactivaciones de los proxies de UI se conservan.
- Los antiguos decals de sombra del donante siguen sin geometría; activarlos no recupera el rectángulo incorrecto del donante. Los materiales transparentes y haces conservan su clasificación anterior.
- UI, textos de los 23 idiomas, materiales, swatches, rigs, animaciones y comportamiento de negocios quedan fuera de estos cambios.

## Validación y entrega

`tools/prepare_shadow_lods_0310.py` guarda las cadenas de recursos del paquete realmente instalado y el contrato de los objetos nativos de FullBuild0. `verify_shadow_lods_0310.py` comprueba independientemente ambos recursos, sus límites, los flags del MLOD alto y la preservación binaria. El lector de IL no ejecuta métodos del juego. Tres controles negativos rechazan los límites anteriores, un enlace alto sustituido por el bajo y las desactivaciones de la DLL anterior.

La entrega exige compilación con referencias reales, 59 suites, las verificaciones anteriores y lectura completa de recursos tras empaquetar. El staging y respaldo viven en `D:/TS3_Modding_Build/OFB/shadow_lods_0_30_10/`.

Para la comprobación manual, colocar un objeto, esperar a que termine de cargar y acercar/alejar la cámara. Comprobar después de cargar la partida y tras cambiar entre estados llenos/vacíos o encendidos/apagados. No se necesita guardar una prueba fallida.

Referencia de formato: [MODL y entradas de LOD](https://modthesims.info/wiki.php?title=Sims_3:0x01661233). Los valores concretos de selección usados aquí proceden de los archivos nativos registrados en el staging.
