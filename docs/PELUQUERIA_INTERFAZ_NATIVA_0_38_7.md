# Peluquería: «Cambiar apariencia» con interfaz nativa de TS3 — 0.38.7

Base: el paquete exacto de la 0.38.6. Petición del usuario (8/12/2026): una interfaz nativa, bonita y bien integrada para «Cambiar apariencia», como la de comprar mascota. Tras ver las fotos del banco: «Yes, replace it».

![Ventana nativa](peluqueria_interfaz_nativa_0_38_7.jpg)

## Qué cambia

La ventana convertida de TS2 se sustituye por una ventana hecha con arte nativo de TS3. Se construye con `tools/build_salon_native_ui_0387.py`. Mide 712×536 y sigue la misma composición que la ventana de mascotas:

- **Marco y paneles.** Marco modal, brillo del título, paneles azules y tarjeta blanca, igual que en la ventana de mascotas.
- **Título.** «Cambiar apariencia», con el nombre del cliente debajo (nuevo).
- **Vista 3D.** Usa la placa de miniatura de las fichas de adopción. Debajo está el control de cámara de CAS:
  - **+**: rostro;
  - **−**: cuerpo entero;
  - **flechas**: girar al Sim (nuevo).
- **Categorías.** Las 7 categorías son pestañas de CAS (botones de CASPhysical) con los iconos del juego:
  - peinado;
  - maquillaje;
  - gafas;
  - maquillaje de fantasía;
  - cejas;
  - vello corporal;
  - barba.

  La pestaña abierta se dibuja delante de la tarjeta, como una carpeta.
- **Tintes.** Son los mismos 5 colores, con las muestras de color de pelo de CAS (HairColorPresetGridItem): carcasa, capas teñidas y marco de estado.
- **Zonas.** Las zonas de maquillaje y de vello corporal se eligen con ◄ nombre ►. En TS2 solo había un botón que avanzaba; ahora también se puede retroceder.
- **«Quitar».** Pasa a ser el botón papelera de CAS, con su descripción emergente.
- **Rejilla.** 12 fichas de 4×3 y paginador con las flechas de ItemGrid.

No hay textos nuevos: las 23 tablas de cadenas no cambian. Todas las imágenes son arte instalado del juego. La única excepción es el anillo de la cámara, que ya iba en el paquete desde la ventana de mascotas.

## Código

- **`SalonAppearanceDialog.cs`.** Abre siempre `Elanvr.OpenForBusiness.SalonAppearance.NativeSelect` (base `0xD0FD4000`). Usa los mismos IDs relativos, más estos nuevos:
  - `0x09`: nombre del cliente;
  - `0x32` y `0x33`: zona anterior y nombre de zona;
  - `0x72` y `0x73`: giro de la cámara.

  Las selecciones se redibujan después del clic, como en la ventana de mascotas.
- **`ClothingSimPreview.cs`.** Nuevo `AdjustView`: las flechas de giro también funcionan con humanos.
- **`OFBLayoutLocalization.cs`.** Se quita la entrada de la ventana retirada.
- **`Bootstrap.cs`.** Versión 0.38.7.

## Recursos

- Se sustituye la DLL.
- Se añade el layout nativo.
- Se retiran el layout antiguo `Elanvr.OpenForBusiness.SalonAppearance` y las imágenes que solo usaba él.

El resto de recursos de la 0.38.6 se conserva byte a byte. El paquete es único y completo, sin DLL en Overrides.

## Validación

- **Banco de pruebas (escenario `salon_native`).** Ratón real, ejecución `20261208_084816`. Pasaron 25 de 25 comprobaciones y la aceptación devolvió la selección. Se revisaron los cuadros del vídeo.
  - **Comprobaciones:** ficha de peinado, páginas, tintes, giro, rostro/cuerpo, las 7 pestañas, zonas siguiente/anterior, fichas de maquillaje/gafas/cejas, quitar y zona de vello.
  - **Fallos de la primera ejecución, corregidos:**
    - el nombre caía en la pestaña de cejas por un conflicto de ID;
    - el icono de gafas elegido al principio está borrado por el parche `DeltaBuild0`, así que ahora se usa el de CASClickOnSim;
    - las flechas de página venían ocultas desde ItemGrid.
- **Puerta de regresión.** 59 suites.
- **Pendiente:** validación del usuario en partida.

## Conocido

- Las miniaturas y la vista 3D tardan aproximadamente un segundo en repintarse tras un cambio, mientras TS3 las genera.
- Los verificadores antiguos de la peluquería 0.28.x siguen apuntando a la ventana retirada. No forman parte de la puerta de 59 suites:
  - `verify_salon_modal_0286`;
  - `verify_salon_acceptance_0287`;
  - `verify_salon_runtime_0284`;
  - `tests/SalonModalUiTests.cs`.
- `tools/native_image_index.py` respeta ahora las bajas de `DeltaBuild0` (entradas de tamaño `0xffffffff`). El parche borra 3830 imágenes de interfaz antiguas.
