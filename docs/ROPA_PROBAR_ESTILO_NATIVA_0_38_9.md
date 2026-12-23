# Tienda de ropa: «Probarse ropa» y «Cambiar estilo de vestir» con interfaz nativa de TS3, y miniaturas con el color real — 0.38.9

Base: el paquete exacto de la 0.38.8. Peticiones del usuario (8/12/2026):

- «ahora quiero que hagas lo mismo con la interfaz de "Probarse Ropa" y "Cambiar estilo de vestir"»;
- «verificar por qué al seleccionar una prenda … la ropa que se aplica al sim sí es la prenda seleccionada pero no con la coloración que se ve en el thumbnail del botón» (en las tres ventanas de ropa);
- aprobación de las diferencias con TS2: «Sí, apruebo».

![Ventanas nativas](ropa_probar_estilo_nativa_0_38_9.jpg)

## Qué cambia en las ventanas

Las dos ventanas convertidas de TS2 se sustituyen por ventanas hechas con arte nativo de TS3. Se construyen con `tools/build_clothing_try_style_native_ui_0389.py` y siguen el mismo esquema que «Comprar ropa» (0.38.8), con el margen derecho a W−35.

- **«Probarse ropa»** (466×432). Igual que en TS2, no tiene vista 3D: solo la tarjeta con las categorías y la rejilla de prendas.
- **«Cambiar estilo de vestir»** (712×536). Vista 3D a la izquierda, con el control de cámara de CAS (rostro, cuerpo entero y giro), y la tarjeta a la derecha.
- **Categorías.** Son los botones redondos de CAS: parte superior, parte inferior, conjuntos y calzado. Calzado tiene ahora su propio botón.
- **Rejilla.** Fichas cuadradas: 4×2 en Probarse y 4×3 en Estilo. El paginador usa las flechas de ItemGrid y muestra «n / m» en lugar de la barra deslizante.
- **Aceptar y cancelar.** Van en el saliente inferior del marco, como en las otras ventanas nativas.

Diferencias con TS2 aprobadas por el usuario:

- Probarse sigue sin vista 3D, como en TS2;
- botón de calzado aparte;
- fichas cuadradas de 4×2 y 4×3;
- paginador «n / m» con flechas;
- control de cámara en Estilo, con el anillo de CAS ya aprobado para mascotas;
- categorías arriba a la izquierda del panel.

No hay textos nuevos: las tablas de cadenas no cambian.

## Miniaturas con el color real (las tres ventanas de ropa)

![Antes y ahora](ropa_miniaturas_color_0_38_9.jpg)

**Causa.** La miniatura de una prenda de CAS se pide con el **ID** de su variante de color (`CASUtils.PartDataGetPresetId`), igual que hace el CAS nativo (`CASClothingRow`). Las ventanas pasaban su posición en la lista. El color aplicado al Sim sí se tomaba por posición, así que la prenda era la correcta pero la miniatura enseñaba otra variante. En el juego base, las 780 prendas con varios colores tienen IDs distintos de sus posiciones (por ejemplo, posiciones 0, 1, 2, 3 → IDs 5, 1, 4, 2).

**Corrección.**

- **Catálogo** (Comprar y Probarse): la miniatura usa el ID de la variante.
- **Prendas que el Sim ya tiene** (Estilo): se busca la variante del juego que coincide con el diseño que lleva puesto. Los dos diseños se normalizan antes de comparar, como hace `CASCompositorController`, porque el diseño guardado en el conjunto del Sim tiene otro formato que el del preset.
- **Diseños sin variante del juego** (recoloreados en CAS): el CAS solo dibuja su miniatura cuando el diseño está guardado como preset de la prenda. La ventana lo registra temporalmente (`CASUtils.PartDataAddDesignPreset`, que devuelve la posición del nuevo preset; se convierte a ID). Al cerrar la ventana lo retira por ID (`PartDataRemoveDesignPreset`). No se escribe ningún archivo.

## Código

- **`ClothingCollectionDialog.cs`.**
  - Probarse abre `Elanvr.OpenForBusiness.ClothingTry.NativeSelect` (base `0xD0FD7000`) y Estilo `Elanvr.OpenForBusiness.ClothingStyle.NativeSelect` (base `0xD0FD8000`). Usan los mismos IDs relativos que Comprar: `0x20`–`0x23` categorías, `0x61` página, `0x100+n` fichas y `0x70`–`0x73` cámara (solo Estilo).
  - Miniaturas: `ThumbPreset` calcula el ID de cada prenda y lo guarda para la ventana; `RemoveTempPresets` retira los presets temporales en `Dispose`.
  - Trazas: `CLOTHING_THUMB_TEMP` y `CLOTHING_THUMB_TEMP_REMOVE` anotan cada preset temporal y el número de presets antes y después.
- **`OFBLayoutLocalization.cs`.** Se quitan las entradas de las dos ventanas retiradas.
- **`Bootstrap.cs`.** Versión 0.38.9.

## Recursos

- Se sustituye la DLL.
- Se añaden los dos layouts nativos.
- Se retiran los layouts antiguos `Elanvr.OpenForBusiness.ClothingTry` y `Elanvr.OpenForBusiness.ClothingStyle`, y las imágenes que solo usaban ellos.

El resto de recursos de la 0.38.8 se conserva byte a byte. El paquete es único y completo, sin DLL en Overrides.

## Validación

- **Banco de pruebas, ratón real** (`tools/bench_mouse.py`). Se revisaron los cuadros de todos los vídeos.
  - **`clothing_try_native`.** Ejecuciones `20261208_122710` (12/12) y `20261208_141034` (PASS, 15 clics): fichas, páginas, 4 categorías y aceptar. Las miniaturas del catálogo muestran cada variante con su color.
  - **`clothing_style_native`.** Ejecuciones `20261208_125848` y `20261208_135415` (PASS, 16 clics): fichas, giro, rostro/cuerpo, 4 categorías y aceptar. En la segunda, la miniatura coincide con lo que lleva la vista 3D (camisa de cuadros marrón, vaquero oscuro).
  - **Fallos de ejecuciones intermedias, corregidos:**
    - `20261208_133610`: `PartDataAddDesignPreset` devuelve la posición, no el ID; ahora se convierte a ID;
    - `20261208_134650`: TS3 se cerró durante la carga del solar, antes de abrir la ventana, con C: casi lleno; la repetición pasó.
- **Tests de interfaz de ropa del gate.**
  - `run_clothing_ui_selection_tests.py`: 79 comprobaciones, incluidas las miniaturas por ID, la comparación normalizada y la retirada del preset temporal;
  - `run_clothing_ui_flow_tests.py`: 22 comprobaciones;
  - `run_clothing_selected_trial_tests.py`: 22 comprobaciones.
- **Puerta de regresión.** 59 suites.
- **Pendiente:**
  - validación del usuario en partida;
  - ver en partida el preset temporal con un diseño recoloreado en CAS (el Sim del banco no tenía ninguno).

## Conocido

- Las miniaturas de las prendas y la vista 3D aparecen progresivamente, mientras TS3 las genera.
- Las ventanas de peluquería y de uniformes de empleados siguen pidiendo la miniatura con la posición de la variante.
