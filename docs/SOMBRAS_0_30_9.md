# Sombras de los objetos porteados — 0.30.9

## Causa y reparación

Los exportadores de las mallas visibles retiraron `ShadowCaster` (`0x10`) y borraron las entradas de MODL con ID mayor o igual que `0x10000`. Evitar el rectángulo de sombra del donante era correcto; retirar también el contrato de sombras proyectadas dejaba los objetos sin su sombra solar.

La reparación parte exclusivamente del paquete 0.30.8 aceptado. Añade 490 recursos MLOD de sombra para los 245 modelos que contienen superficies opacas: muebles, estados llenos/vacíos y encendidos/apagados, accesorios físicos y todas las piezas de los trece estilos de toldo. Cada MODL referencia un LOD de sombra próximo y otro lejano con el mismo umbral de distancia que su correspondiente malla visible.

Las sombras se generan de la geometría visible final, en su orientación y escala actuales. Usan el contrato nativo `ShadowMap`, vértices SHORT4 de ocho bytes, W cero, PosScale/PosOffset por modelo, índices diferenciales y VBSI válidos. El material se contrasta con un recurso nativo y 80 MLOD solares de FullBuild0. Son siluetas simplificadas estáticas como las de estos objetos nativos; no añaden otro controlador de animación. Los grupos opacos visibles recuperan además el flag nativo ShadowCaster.

El vidrio con mezcla suave, los haces aditivos y el indicador flotante quedan fuera de la silueta opaca. El vaso transparente y Magisplay son transparentes por completo; no se les inventa un bloque opaco. Los recortes de textura conservan la aproximación geométrica de ShadowMap del juego.

`EnableDropShadow(false)` controla el decal de contacto del antiguo donante, cuyos grupos siguen vacíos. No desactiva el MLOD solar nuevo. Esta entrega restaura sombras proyectadas; no añade rectángulos de contacto arbitrarios bajo objetos elevados, letreros de pared, accesorios sujetos a un Sim o toldos.

## Preservación y verificación

- 490 recursos visibles cambian únicamente sus flags de proyección y las dos referencias de MODL. Todos los otros chunks visibles conservan exactamente sus bytes: vértices, topología, UV, skin, materiales y recetas de color.
- El código de juego 0.30.8 conserva sus bytes salvo el número de versión. Todos los CLIP/JAZZ, la UI, los rigs, la visibilidad de toldos según paredes, los apoyos y las 23 tablas de idioma se conservan.
- El lector Python independiente comprueba referencias, escala, desplazamiento, topología, límites y reproyección desde tres direcciones de luz de las 490 mallas. Dos controles negativos rechazan la entrega anterior y una sombra desplazada artificialmente.
- Se exige compilación real, las 59 suites y lectura completa del paquete antes de instalar.
- El resultado visual y las sombras bajo los ajustes gráficos concretos del usuario requieren comprobación dentro de TS3. Las pruebas de archivos no ejecutan el render nativo.

## Evidencia y reproducción

Staging: `D:/TS3_Modding_Build/OFB/shadows_0_30_9/`. Sus manifiestos registran hashes, exclusiones y procedencia. `tools/prepare_shadows_0309.py`, `build_shadows_0309.py` y `verify_shadows_0309.py` operan en esta etapa aislada, sin regenerar los snapshots históricos. La receta de esta reparación debe aplicarse a los modelos finales de futuras exportaciones antes de empaquetarlos.

Referencias contrastadas: [MLOD y flags de malla](https://modthesims.info/wiki.php?title=Sims_3:0x01D10F34), [MODL y LOD solares](https://modthesims.info/wiki.php?title=Sims_3:0x01661233), [procedimiento de creación de sombras](https://modthesims.info/t/584507). La compresión y los parámetros se leen también en los recursos nativos instalados, no solo en la documentación.

## Comprobación visual sugerida

Tras reiniciar TS3 con la nueva versión, observar de día en exterior un frigorífico, un perchero, un probador, la silla de salón y un toldo con postes. Girarlos y alejar la cámara permite comprobar ambas distancias de sombra. Revisar también que al bajar o recortar paredes el toldo y su sombra desaparezcan juntos.
