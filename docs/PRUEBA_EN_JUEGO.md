# Primera prueba en TS3

**Todavía no realizada.** Esta guía permite convertir la primera implementación en evidencia dentro del juego. Empieza con los casos 1–5; no hace falta probar todo antes de informar un primer error.

## Preparación

- Usa una copia de partida o una nueva, velocidad normal y el responsable en su vivienda.
- Coloca una caja de compra de Trotamundos o de Movida en la facultad sobre una encimera. La caja de consignación no sirve para el cobro de tienda.
- Coloca tres artículos sencillos del catálogo, sin contenido ni uso.
- Anota fondos del propietario. Conserva la hora de cualquier fallo y los archivos nuevos `ScriptError*.xml` de la carpeta de usuario.
- Mantén una única versión del paquete. Para identificar conflictos, una segunda prueba puede usar únicamente el nuevo paquete y el framework de mods; no borres otros mods ni sus partidas.

## Casos y resultados esperados

| Nº | Acción | Resultado esperado | Qué detecta |
|---:|---|---|---|
| 1 | Cargar partida y entrar en Vivir | Aparece Computadora → Abren Negocios → Administrar negocios | Activación e inyección |
| 2 | Abrir y cancelar la gestión varias veces | Títulos y cabeceras legibles; una sola entrada de menú; ventanas cierran | STBL, navegación y duplicados |
| 3 | Registrar tienda en casa y marcar tres artículos | Cada artículo muestra examen/compra y precio; no cambian fondos aún | Propiedad y stock |
| 4 | Abrir, atender caja y esperar clientes | Cliente llega, examina y puede ir a caja; el cajero hace gesto nativo | Reclutamiento, ruta y sincronización |
| 5 | Completar una compra | Fondos vendedor suben por el precio; comprador pierde lo mismo; objeto en su inventario; expositor agotado | Transferencia y cobro |
| 6 | Cliente compra varios artículos | Un solo gesto de caja y total conjunto; productos únicos, no copias | Cesta y confirmación única |
| 7 | Reponer un artículo del catálogo | Un reemplazo en su lugar; fondos bajan por coste mostrado; marcador desaparece | Coste y colocación |
| 8 | Vender producto fabricado e intentar reposición | Requiere otra unidad real; no aparece una copia gratis | Fabricación e inventarios |
| 9 | Cerrar mientras cliente va a caja | Sin cobro nuevo tras cierre; clientes salen; trabajadores siguen para limpieza/reposición hasta enviarlos a casa | Cancelación y estado |
| 10 | Guardar, cerrar y volver a cargar | Negocio y stock correctos; no salario por tiempo de carga; visitas reconstruidas | Persistencia y limpieza |
| 11 | Contratar y hacer trabajar una hora | Salario proporcional transferido al hogar trabajador; sin duplicar pago | Nómina |
| 12 | Dar descanso y despedir | Pausa sin salario; salida de rol al despedir; deuda tratada con fondos disponibles | Autonomía y deuda |
| 13 | Dejar negocio con gerente elegible | Operación física remota; sin gerente, cierre | Gestión remota |
| 14 | Alcanzar rango, perderlo y recuperarlo | El rango cambia; recuperar el mismo máximo no concede otro punto | Progresión |
| 15 | Usar ventaja social y enseñar insignia | Solo acciones desbloqueadas; efectos limitados y visibles | Recompensas y enseñanza |
| 16 | Restaurante con carta y empleados capaces | Comida real preparada y entregada; cobro una vez tras entrega | Cadena de cocina y sincronización |
| 17 | Salón, cambio correcto y fallido | Correcto cobra una vez; fallo sin pago y con efecto de fidelidad | Callback de estilismo |
| 18 | Cliente jugable acepta entrada por tiempo y sale | Cobro proporcional durante estancia; se detiene al salir/cancelar | Admisión |
| 19 | Retirar todos los negocios, guardar y quitar paquete | Marcadores/roles propios eliminados; solares y objetos conservados | Desinstalación |

## Qué enviar si falla

1. Número del caso y acción exacta.
2. Captura del menú, ventana o Sims detenidos.
3. Error nuevo completo si lo hay; una imagen de la notificación no sustituye el archivo XML.
4. Si la caja tenía ya un comerciante NPC, si el cliente llegó a la encimera y si ambos iniciaron el gesto.
5. Si ocurrió antes o después del pago o del guardado.

No des por validada una compra solo porque aparezca una notificación: comprueba objeto, fondos y expositor. No guardes sobre tu única partida mientras se investiga un fallo.

## Interfaz 0.2.0

Comprobar las seis secciones, tooltips de los iconos, retratos de cliente/empleado, paginación con siete personas y cuadro de 25 ventajas. La compra de un nivel no disponible no debe gastar puntos. Minimizar/cerrar y cambiar de Sim no debe dejar ventanas huérfanas. Abrir la app LlamaEats mientras el control comercial está visible debe funcionar. Cerrar, enviar personal a casa y convocarlo son tres acciones distintas.
