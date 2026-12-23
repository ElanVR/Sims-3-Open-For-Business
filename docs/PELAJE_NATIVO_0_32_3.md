# Formas de pelaje del comprador 0.32.3

La inspección de `FEEDBAA5_original.txt` corrigió una interpretación inicial: los cinco botones FEEF2002/FEEF2000/FEEF2003/FEEF2001/FEEF2004 no filtran manchas y rayas. Sus captions originales son Smooth/Shag/Flowing/Furry/Curly, y sus tooltips remiten a CAP STR#97:2E–32. El panel de gatos incluye solamente Smooth, Flowing y Furry; los otros dos son exclusivos del panel de perros.

La adaptación utiliza funciones reales de TS3, sin el modelo global de CAS. `CAPFurShapes` selecciona un `FacialBlend` del tipo `93D84841`, aplica `1.5` a la forma seleccionada y cero a las otras formas compatibles. `CASLogic.FurBlendFitsSpecies` consulta compatibilidad con especie/edad, trata Elder como Adult y omite `F00C03E0A5390E48`. `CAPCCMAdvanced` usa `SimBuilder.FurMap`, `NumCurls` y `CurlPixelRadius`; sus límites originales son 0–3 rizos y 0–1.5 radio.

Los perfiles privados del mod combinan esos canales nativos: Smooth busca Short; Shag busca Havanese/Terrier/Schnauzer; Flowing busca LongCombed/Long/GoldenRetriever/Collie; Furry busca Fluff/Samoyed/ChowChow/Pomeranian; Curly busca Poodle/Bichon/KerryBlue y usa 2.5 rizos/radio1. Las preferencias se prueban contra la compatibilidad nativa de los recursos instalados; un perfil sin forma compatible queda indisponible. Los cinco DDS de grano `adBody_fur_fine`, `medFine`, `med`, `medCoarse` y `coarse` existen en el grupo EP5 `48000000`. La selección no cambia las capas de marcas del animal.

Estos cinco perfiles son una adaptación de las formas de TS3 a los botones originales de TS2. No son una conversión de las mallas de pelaje de TS2 ni se presentan como parámetros binarios idénticos a TS2. El arte y los textos de la ventana conservan su procedencia original. La galería de marcas muestra las partes nativas compatibles completas, sin inventar categorías de rayas/manchas a partir de los botones de pelaje.

`PetCustomization.FurStyle` se copia en cada snapshot de edición. El constructor privado conserva la plantilla del animal entre cambios y aplica el perfil antes de los modificadores corporales. El catálogo de formas se cachea por especie/edad para evitar búsquedas por cada repintado del diálogo. No se modifican el comprador, animales residentes ni el render humano de ropa.

La batería de personalización ejecuta ahora 112 comprobaciones y 11 controles negativos, incluidas la copia del estado, modificación de silueta, limpieza de perfiles rivales, conservación del pelaje sin selección, restricciones de gato, compatibilidad Elder→Adult y límites de creación. El motor, el render y la serialización real de TS3 siguen pendientes de validación en el juego.

Evidencias: `pet_buy_ui_0_32_3/research/marking_names/` guarda la lectura NMAP de los FullBuild nativos, la descompilación de SimBuilder/CAPFurShapes/CAPCCMAdvanced y la comprobación de claves de recursos.
