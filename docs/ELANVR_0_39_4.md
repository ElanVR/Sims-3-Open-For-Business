# Abren Negocios TS3 — 0.39.4 (18/12/2026)

Revisión a fondo del reabastecimiento. Solo cambia la DLL: todos los demás recursos son idénticos a la 0.39.3.
Sustituye al `Elanvr_OpenForBusiness_TS3.package` anterior (un único archivo, nada en Overrides).

## Errores corregidos

1. **Los empleados nunca reponían ingredientes.** El empleado de reposición, el gerente y la «Reposición automática»
   solo reponían un ingrediente si encontraban uno idéntico en un inventario. Ahora reponen los contenedores llenados con
   «Abastecer ingredientes...» y los ingredientes colocados a mano comprándolos al por mayor (si el dueño tiene fondos).
2. **Un ingrediente en una vitrina refrigerada no se podía reponer, ni siquiera a mano.** Se confundía con un plato
   cocinado y se buscaba la comida preparada correspondiente.
3. **Con dos o más empleados de reposición solo trabajaba el primero.** Ahora cada uno toma el primer producto que nadie
   está reponiendo, y dos empleados nunca van al mismo producto.
4. **Un producto imposible de reponer bloqueaba al empleado.** Ahora lo salta; si una reposición falla, ese producto espera
   una hora de juego y el empleado sigue con los demás.
5. **Sin fondos, el empleado hacía la animación entera para nada, una y otra vez** (mercancía, ropa, mascotas). Ahora ni
   la empieza. Las mascotas de las tiendas públicas siguen siendo gratis.
6. **«Reponer» en un contenedor sin fondos lo vaciaba** (se quitaban las unidades vendidas antes de comprobar el pago).
7. **Un empleado no podía reponer un ingrediente colocado a mano** (el dueño sí): la unidad nueva pasaba por el inventario
   del Sim. Ahora el ingrediente comprado al por mayor va directo a su hueco, para el dueño y para el empleado.

## Sin cambios (revisado)

Mercancía de catálogo (clon de la plantilla, precio de catálogo menos el descuento de mayorista), platos cocinados,
objetos del banco de trabajo y demás objetos fabricados (necesitan otra unidad igual; no se compran), ropa, mascotas,
mascotas pequeñas, coches y tiendas públicas del barrio.

Pendiente de tu decisión: «Reponer» sigue apareciendo sin fondos (el Sim hace la animación y no repone).

## Validación

- 59 suites de regresión: PASS.
- Banco `produce` (TS3 real): reposición del dueño en los dos modos, y una fase nueva en la que un empleado de reposición,
  solo, repone 2 unidades del contenedor a granel, un ingrediente colocado a mano, uno en una vitrina refrigerada y los
  demás ingredientes vendidos (tomate, ajo, café): PASS.
- Pendiente: validación nativa en tu partida.
