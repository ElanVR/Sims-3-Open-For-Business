# Corrección del catálogo — 0.5.1

## Problema observado

El usuario confirmó que la caja de 0.5.0 no aparece en Electrónicos → Varios, incluso después de quitar el filtro de contenido personalizado. Las comprobaciones anteriores validaban categoría, enlaces y nombres, pero no comparaban todos los indicadores de publicación con objetos nativos visibles.

## Corrección preparada

- Se reemplaza el estado de catálogo `0x49` por `0x61`, que coincide con las nueve definiciones nativas de Electrónicos → Varios examinadas: producción y esquema de entrada, con visibilidad habilitada. Se elimina el indicador ShippingProduct que se había añadido al clonar.
- Los identificadores textuales internos de nombre y descripción ahora son propios del mod. Ya no quedan `CatalogObjects/Name:RegisterGeneral` ni `CatalogObjects/Description:RegisterGeneral` en el bloque de catálogo. Los GUID y las tablas de texto siguen resolviendo el nombre **Caja registradora — Abren Negocios**, por **§750**.
- Se mantiene la categoría Electrónicos → Varios, disponibilidad residencial/comunitaria, colocación sobre encimera y clase exclusiva del objeto.
- Al cargar, se consulta el catálogo nativo mediante `UserToolUtils.GetProduct` y se registra si TS3 reconoce el objeto, su nombre y su precio. No se crea ningún objeto adicional ni se cambia la partida para realizar este diagnóstico.

Estos cambios corrigen diferencias verificables en el paquete; **la aparición efectiva en el catálogo requiere una nueva prueba dentro de TS3**. No se afirma que las verificaciones externas reproduzcan la carga del catálogo nativo.

## Prueba

Tras sustituir el paquete con TS3 cerrado y regenerar scriptCache, abre Comprar → Electrónicos → Varios. Pulsa **∞** en el filtro lateral para mostrar todo y busca la caja de §750. Prueba su colocación sobre una encimera, dejando acceso delante y detrás.

Si sigue ausente, el registro `OpenForBusinessTrace`, con texto `CashRegister catalog`, permitirá distinguir entre una definición no reconocida por el motor y un producto reconocido que queda oculto en el catálogo. Los registros son archivos ScriptError XML de la carpeta de usuario de TS3; ese nombre también se utiliza para diagnósticos informativos.

Referencia técnica: el bloque Common de [s3pi CatalogResource](https://github.com/marcos4503/sims3-package-interface) define los indicadores de publicación. La comparación principal se realizó contra las definiciones originales de teléfonos, relojes, alarmas y otros objetos de tu instalación local. No se modificaron esos objetos.
