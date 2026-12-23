# Revisión 0.3.0: referencias del usuario y flujo de negocio

## Evidencia revisada

Se leyó el documento «Para abrir un negocio debería de existir la interacción.docx» y se inspeccionaron sus 17 imágenes. El original se conserva intacto. Las imágenes extraídas permanecen como investigación local; no se incluyen en el paquete ni en el archivo de código fuente.

También se interpretaron recursos originales de las instalaciones EP3 y EP9 de TS2. El lector distingue correctamente las entradas DBPF de 20 y 24 bytes. La lectura de BHAV conserva los saltos y marca explícitamente las primitivas del motor que todavía no se han resuelto: esto es desensamblado selectivo, no una decompilación completa del motor.

| Referencia del Word | Reconstrucción en esta revisión |
|---|---|
| 1–2: abrir negocio y confirmar | Computadora/teléfono → Negocio → Abrir Negocio en Casa; sí/no; registro y apertura |
| 3: indicador compacto | Indicador circular con piel e iconos nativos de TS3, rango y minimizar |
| 4: fidelidad | Panel lateral con retratos, estrellas dibujadas con imágenes nativas y datos del cliente |
| 5–8: empleado, habilidades, insignias | Panel lateral con tres pestañas, salario justo, tareas, siete barras y medallas |
| 9: caja | Movimientos de siete días, balance desde la apertura y beneficio acumulado |
| 10: negocio | Rango, estrellas, avance al siguiente rango, responsable y operaciones |
| 11: herramientas | Siete niveles, margen orientativo y herramienta para clicar productos del solar |
| 12: ventajas | Cinco ramas por cinco niveles; celdas cuadradas, niveles inferiores abajo, conectores y marcas nativas |
| 13: menú tras abrir | Contratar empleados para este solar y Cerrar Negocio; cierre definitivo separado del cartel |
| 14–15: contratar | Ventana específica con candidatos, retrato, salario, ocupación, habilidades, insignias y selección múltiple |
| 16: precio | Selector semicircular de siete niveles, cara nativa según el nivel y confirmar/cancelar |
| 17: indicador de empleados | Indicador gráfico nativo proyectado sobre los empleados presentes; no sustituye el plumbbob |

**Estado de verificación:** estas funciones están implementadas en el código. La compilación, las pruebas de reglas y la verificación de recursos no confirman su apariencia, coordenadas, rutas o persistencia dentro de TS3. Los indicadores sobre empleados y el selector del solar requieren especial atención en la prueba real.

## Secuencia de juego

1. Desde casa, un adulto del hogar usa **Negocio → Abrir Negocio en Casa**. En el Sim, el menú se anida en **Smartphone → Negocio**.
2. El diálogo consulta si desea abrir. Cancelar no registra ni abre nada. Confirmar crea una tienda doméstica sin coste de registro y la abre al público.
3. Aparece el indicador del negocio. Los vecinos elegibles empiezan a ser convocados por el controlador; tardan en llegar según su ruta. Abrir sin caja está permitido, pero se avisa de que hace falta una caja compatible sobre encimera y cajero para cobrar.
4. En **Herramientas**, elegir un nivel cambia el precio de los productos que se marquen a continuación. **Poner a la venta** activa una herramienta en modo Vivir: clicar un producto lo marca; clicar un producto marcado lo retira. Los objetos ocupados, contenedores con contenido y elementos esenciales del solar se rechazan.
5. **Esc**, pulsar de nuevo la herramienta, cambiar de Sim, salir del solar, abrir un diálogo o dejar el modo Vivir termina la herramienta. Se liberan sus eventos y se restaura el control normal del mundo cuando corresponde. No se toma una herramienta de Construir/Comprar que ya esté activa.
6. **Contratar empleados para este solar** abre candidatos. Seleccionar un empleado añade una marca; volver a pulsar lo quita. Se puede seleccionar más de uno, hasta ocho contando la plantilla actual. Confirmar revalida cada candidato y contrata; Cancelar descarta la selección. No se cobra por la selección.
7. En el panel de empleados se asigna trabajo y salario. La demanda salarial utiliza las siete habilidades mostradas y las insignias. Se leen también habilidades de Sims no instanciados. La ocupación anterior se conserva en esta revisión: su coexistencia con el empleo comercial es una adaptación pendiente de revisar, no una equivalencia exacta con TS2.
8. La caja permite **Ser personal de Caja** y **Ajustar el precio a todo**. La segunda operación solo cambia los precios al aceptar el diálogo y reemplaza también los precios fijos anteriores.
9. El cartel **Cerrar negocio** detiene nuevas visitas. Quienes ya están esperando en caja pueden terminar el pago; el personal sigue en turno para cobrar pendientes, limpiar o reponer. **Enviar personal a casa** termina ese turno.
10. Desde el teléfono, **Cerrar Negocio** elimina un negocio en casa después de otra confirmación: intenta liquidar salarios, libera clientes/empleados y retira marcadores. Conserva los objetos y el solar. Los locales comunitarios se gestionan desde su indicador/solar; no se eliminan mediante el cierre doméstico.

## Precios

Los siete niveles originales se aplican respecto al precio del proveedor: 50%, 80%, 105%, 115%, 125%, 150% y 200%. Se traducen al valor de catálogo y al descuento de proveedor del mod. El selector muestra un ejemplo de §100 y un margen **bruto**; no representa beneficio después de salarios. Los artículos fabricados usan su valor propio. La reposición y los descuentos de proveedor ya existentes se conservan.

Elegir un nivel en Herramientas afecta a futuros productos. El comando de la caja cambia todos los productos marcados. Estas dos operaciones no deben confundirse.

## Investigación del código original

El programa reproducible `tools/research_phone_flows.py` inspecciona ocho rutinas en EP3 y en sus versiones EP9:

- `7FB06133:1006`, **CT - Start Business**: llama a **Shops - Open Store**.
- `7FD46CD0:0528`, **Business - Hire Employee**: llama a **CT - Business - Get Fair Wage** y a la validación del identificador del vecino.
- `7FD46CD0:04EF`, **CT - Business - Get Fair Wage**: consulta el total de habilidades y el recuento de insignias por metal.
- `7FA27AF4:1006/1008/1009/100C`: pruebas y variantes de contratación telefónica; las variantes esperan una notificación del UI. EP9 añade una prueba de vacaciones.
- `7F028F29:1069`: prueba de carteles de apertura/cierre del solar.

La rutina de salarios tiene 17 nodos y la contratación 49 en ambas versiones. Las constantes salariales originales contienen una base de 15 y cantidades 5/10/15 asociadas a los niveles de insignia. La adaptación mantiene esa estructura y utiliza habilidades propias de TS3; no ejecuta BHAV de TS2.

Los recursos UI originales del grupo `A99D8A11` separan el indicador (`ABBA8000`), información (`ABBA8100`), fidelidad (`ABBA8005/8006`), empleados (`ABBA6500`) y ventajas (`ABBA4020`). Esa separación sustenta el cambio de un gran panel central a consultas laterales y ventanas específicas.

La [guía oficial de Prima](https://www.scribd.com/document/53211579/The-Sims-2-Open-for-Business-Prima-Official-eGuide) confirma el comienzo inmediato del negocio doméstico, el límite de ocho empleados y los siete niveles de precio. El [Readme original de EA/Maxis](https://oldgamesdownload.com/manual/the-sims-2-open-for-business-windows-readme-english/) distingue cierre al público y salida del personal. Las restricciones domésticas se respetan: sin gerente ni gestión remota.

## Próximas comprobaciones de portabilidad

- Probar los seis diseños LAYO, los retratos y las capas en el motor UI real.
- Verificar que el selector restaura ratón/teclado tras Esc, cambio de modo, carga y salida.
- Confirmar posición, escala, ocultación y eliminación de los indicadores de empleados.
- Validar apertura, selección múltiple, cobro pendiente al cerrar y recuperación tras guardar/cargar.
- Completar uniformes, restauración de existencias complejas, comercio mayorista en Comprar, reportero físico y servicio de restaurante en mesa.
- Revisar las 25 ventajas contra sus rutinas originales: el comportamiento actual contiene efectos adaptados y no es todavía idéntico.

El port completo sigue en desarrollo. No se distribuyen ensamblados, texturas, modelos ni desensamblados de EA dentro de este mod.
