# Ropa 0.19.5 — selección y carrito

## Correcciones

- Los filtros, las pestañas de catálogo/cesta y las prendas se configuran como botones de selección persistente. La marca verde se conserva al retirar el ratón y al volver a una página con una prenda seleccionada.
- Se corrige el orden de las ocho imágenes que utiliza TS3 para estado normal, desactivado, resaltado, pulsado y las cuatro variantes seleccionadas. Se mantienen los recortes originales de TS2; no se redibuja ni sustituye ninguna textura.
- Las capas decorativas dejan pasar los clics a los controles.
- La validación del carrito acepta prendas humanas con la bandera `CASAgeGenderFlags.Human` nativa (0x100) y el formato antiguo sin especie explícita. La comprobación de compatibilidad trata ambos formatos como humanos, igual que `OutfitUtils.CASAGS_Subset` de TS3. Las prendas de otras especies siguen rechazadas.
- «Añadir a la cesta» actualiza las prendas y el total. Su tooltip explica los bloqueos por falta de selección, duplicado, prenda ya adquirida, existencias o presupuesto.
- Se registran selección y resultado de cada intento de añadir, con clave de prenda, banderas, cantidad, total y motivo. No se registra el XML del diseño.

## Verificación

Las pruebas anteriores utilizaban incorrectamente `Human=0` y una máscara de especie distinta de la nativa. Se han actualizado esos valores y añadido casos con `Human=0x100`, prendas antiguas sin especie y prendas de animales. Esto cubre el rechazo que no detectaban las pruebas anteriores.

Se ejecuta el diálogo real con la interfaz nativa simulada: clicks por coordenadas, orden de capas, estado habilitado, botones toggle y selección tras retirar el ratón. Se comprueban los tres paneles, filtros de cuerpo/edad/sexo, catálogo/cesta, añadir/quitar, cantidad/precio, presupuesto, duplicados, cancelación y liberación de imágenes. Las operaciones de caja y el cobro conservan su flujo existente.

Fuentes primarias locales: `Sims3.UI.DrawableBase.ControlStates`, `Sims3.UI.Button.ButtonTypes`, `Sims3.SimIFace.CAS.CASAgeGenderFlags` y `OutfitUtils.CASAGS_Subset`, extraídas de las bibliotecas instaladas en `research/clothing/native`.

## Prueba en TS3

1. Abrir cada panel y cambiar un filtro. Retirar el ratón y comprobar que el activo sigue verde.
2. Elegir una prenda y comprobar que conserva el borde verde.
3. En comprar ropa, añadir dos prendas distintas, abrir la pestaña de cesta y quitar una. Comprobar la cantidad y el total.
4. Confirmar y continuar hasta el pago habitual.
5. Si falla, ejecutar `ofbcloth dump`, cerrar la consola, dejar correr la simulación y usar `Recoger_diagnostico.cmd` de esta versión.

La verificación local no ejecuta ni representa el motor gráfico de TS3. La apariencia y el flujo final dentro del juego requieren la prueba del usuario.
