# Abren Negocios TS3 0.38.29 — ajustes de asignación de personal

Un único paquete completo, `Elanvr_OpenForBusiness_TS3.package`, que reemplaza al de la 0.38.28.
Solo cambia el DLL; los demás recursos son idénticos byte a byte. No hay ningún DLL en Overrides.

## Cambios (petición del usuario, 10/12/2026, tras jugar la 0.38.28)

1. **Camilla de masajes: «Asignar masajista».**
   - La lista muestra solo empleados contratados. Ya no aparece el Sim de la familia del dueño que abre la
     interacción. Es la misma regla que en la caja, la silla del salón y las mesas de trabajo («Solo empleados»).
   - Los empleados adolescentes pueden dar masajes («Permitir adolescentes»). Antes la camilla exigía
     adulto joven o mayor, y por eso faltaba una empleada en la lista.
   - Para recibir un masaje sigue haciendo falta ser adulto joven o mayor.
2. **Mesas de trabajo: «Asignar fabricante de robótica / juguetes» y «Asignar florista».**
   - Ahora es una interacción inmediata, como en la caja, la silla del salón y el podio. El Sim ya no
     camina a la mesa ni le da la orden al empleado en persona.
   - El puesto queda guardado al instante. Si el empleado está en el solar, de turno y libre, deja lo
     que hacía y va a la mesa enseguida. Si no, la ocupa en su siguiente turno.

## Validación
- Paquete instalado: SHA256 2a04adaa99186654f90f208bf2c8ec113120f27a3679bc0281ed846bc253db61.
- Banco 20261210_134957 PASS.
  - Selector de masajista: Lucia, Diego y Tania (adolescente); el dueño no aparece.
  - Selector de la mesa: el dueño no se mueve (moved=0; inmediato).
  - Tania toma la camilla y completa un masaje sueco (GetOn → Swedish → GetOff → Stretch).
  - El primer intento lo cortó su descanso por necesidades bajas (regla existente para cualquier empleado,
    no propia de los adolescentes). El banco la crea con necesidades bajas.
- compile, 59 baterías (`Ticket gate PASS`), contratos de masaje y limonada, y catálogo de textos.
- Banco en el juego `massage_business`:
  - el selector de la camilla no incluye al dueño y sí a la adolescente Tania;
  - Tania toma la camilla y da un masaje completo;
  - el selector de la mesa se abre sin que el dueño se mueva.

## Volver atrás
La 0.38.28 sigue en `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.28`.
