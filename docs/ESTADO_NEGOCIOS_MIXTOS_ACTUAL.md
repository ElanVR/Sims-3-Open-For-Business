# Estado de negocios mixtos — 0.18.0

Instalada y verificada por SHA256. Paquete actual:
`D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package`.

- SHA256: `f156eb5aeb3590743cde0543cfac580e249808c26408e0b6507f9214cbe0450c`.
- Release y recibo: `D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.18.0/`.
- Respaldo reutilizado: release 0.17.5; scriptCache archivada.
- 27 suites enfocadas PASS; 60 comprobaciones nuevas de métodos de producción.
- No se ejecutó ni controló TS3. Validación en el motor y guardar/cargar pendientes del usuario.
- Sólo cambia S3SA: los otros 1601 recursos son idénticos a 0.17.5.

Un registro por solar ofrece tienda, restaurante y estilismo según sus instalaciones.
Entrada horaria opcional e independiente, con migración de los antiguos locales de
pago. Desaparece la selección/conversión de tipo exclusivo. Las cuentas, empleados,
fidelidad y configuración del solar se conservan; carta y mercancía tienen precios
independientes. No se reemplaza un recibo de mercancía para empezar una comida o
un cambio de imagen. Los clientes autónomos pueden continuar hacia otro servicio
al terminar el anterior; el jugador conserva sus decisiones.

Guía y prueba pendiente: `docs/NEGOCIOS_MIXTOS_0_18_0.md`.
Diagnóstico: `ofbtest start 3` y `ofbdine start 3`; cerrar consola y reproducir.
Si hay fallos: `ofbtest dump`, `ofbdine dump` y collector de la release 0.18.0.

No se afirma paridad 1:1 completa: el salón sigue usando el objeto nativo existente
y la entrada horaria no es todavía el expendedor y flujo de interés original de TS2.
Las otras diferencias del informe funcional siguen pendientes.
