# Abren Negocios TS3 0.38.40 — Sin límite de empleados

Sustituye a la 0.38.39. Es un único `.package` completo. Cambian:

- la DLL;
- las 23 tablas de textos principales (un texto nuevo en cada idioma);
- la ventana de información del negocio y sus 23 tablas de textos.

El resto de recursos son idénticos byte a byte. No se añade ninguna DLL en Overrides.

## Qué cambia

- **Ya no hay límite de 8 empleados por negocio.** Puedes contratar a todos los que quieras desde:
  - la ventana de contratar del teléfono o la computadora;
  - la interacción directa con un Sim.
- **Ventana de contratar:** donde antes ponía «Sims restantes que puedes contratar: N», ahora pone «Personal: N». Cuenta los empleados que tendrás con los que acabas de marcar.
- **Ventana de información del negocio** (botón de la caja registradora en Editar pueblo):
  - El encabezado de la tarjeta de personal dice «Personal: N», sin «/8».
  - Si hay más de 8 empleados, la tarjeta los muestra de 8 en 8. Tiene las mismas flechas ◄ 1 / 2 ► que la ventana de contratar. En la primera página solo aparece ►, y en la última solo ◄.
  - Con 8 o menos, las flechas no aparecen.
- **Aviso al contratar:** «Empleados contratados: N. Personal: N.», sin «/8».

## Límites

- Cada empleado cobra su sueldo por hora, y todos van al solar cuando abres. Con muchos empleados, el gasto en sueldos sube y el solar se llena más.
- Los negocios comunitarios del pueblo siguen gestionando su propio personal, como antes.

## Instalación

Con TS3 cerrado, sustituye el `.package` de la 0.38.39 por este. Las cachés del juego se apartan, no se borran. Las partidas no se tocan.

La nota de la 0.38.39 (empleo formal, trabajo de ensueño y jubilación) va incluida como `EMPLEO_FORMAL.md`.
