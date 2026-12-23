# Negocios mixtos — candidata 0.18.0

Un negocio por solar puede combinar venta de mercancía y ropa, restaurante,
estilismo y entrada por tiempo. Registrar un negocio ya no abre el selector de
tipo. Los negocios existentes se adaptan sin retirarlos ni registrarlos de nuevo.

## Preparar el solar

- **Tienda:** marca mercancía o percheros a la venta y coloca la caja del mod
  sobre una encimera. Asigna un cajero.
- **Restaurante:** coloca podio y cocina comercial del mod, mesas con sus
  sillas o barras con taburetes y una carta con platos incluidos. Asigna
  recepción, cocina y camarero. No necesita una caja de tienda.
- **Estilismo:** conserva la estación de estilismo nativa de TS3 y un estilista;
  también está disponible la interacción existente «Servicio de estilismo».
- **Entrada por tiempo:** se activa expresamente en Configuración → Activar
  entrada de pago. Configura la tarifa en Entrada por hora. Cambiar la tarifa
  por sí solo no activa el cobro. Los locales de pago anteriores conservan el
  servicio al cargar; los demás no empiezan a cobrar entrada automáticamente.
  La aceptación del Sim jugable se gestiona desde el menú del solar.

Los puestos comparten el límite de empleados existente. Cada empleado conserva
su tarea; prepara personal suficiente para atender los servicios simultáneos.
Abrir un solar con una instalación incompleta ya no bloquea los otros servicios.
El servicio incompleto sigue necesitando su equipo para recibir clientes.

## Visitas, precios y cuentas

Los clientes autónomos eligen una actividad entre las instalaciones disponibles;
una elección no se sortea de nuevo en cada actualización. Una cesta sin pagar o
una cola de caja conserva prioridad. Un cliente puede pasar a otro servicio tras
terminar el anterior; algunos se marchan según las decisiones de salida existentes.
Los Sims jugables conservan el control de sus decisiones.

El restaurante no acepta un grupo cuyo líder aún tenga una compra o servicio
pendiente. Los compañeros ocupados no se añaden al grupo. La liberación de una
mesa no completa ni sustituye un recibo de mercancía. La entrada por tiempo es
independiente y no borra la cesta ni cancela la comida al terminar su aceptación.

Precios de mercancía sigue ajustando los objetos. Los precios de la carta se
ajustan en el podio o en Configuración → Precios de la carta. El precio de
estilismo y la tarifa horaria tienen controles propios. Todos los ingresos y
gastos pertenecen al mismo negocio; la fidelidad y empleados siguen asociados
al solar, independientes de los negocios de otros solares.

## Comprobación en TS3

1. Reinicia el juego y usa una copia de la partida. Conserva un negocio existente
   con mercancía y añade podio, cocina y mesas; no lo retires ni cambies de tipo.
2. Abre y convoca a caja, recepción, cocina y camarero. Comprueba una venta y una
   comida simultáneas, desde la llegada hasta el cobro y la limpieza.
3. Con un Sim jugable que tenga una cesta pendiente, termina de pagar antes de
   pedir mesa. Comprueba que no pierde los productos ni se cobra dos veces.
4. Cambia el precio de la carta y verifica que no cambia la mercancía, y viceversa.
5. Guarda y carga con una compra o una mesa pendiente; comprueba sus cobros y
   que el otro negocio del mismo hogar conserva sus cuentas por separado.

Diagnóstico: `ofbtest start 3` observa pagos de tienda; `ofbdine start 3` observa
grupos de restaurante. Cierra la consola y deja correr el juego. Si falla algo,
usa `ofbtest dump` y `ofbdine dump`, y ejecuta Recoger_diagnostico.cmd de esta
versión. La captura de tienda incluye actividad, servicios terminados y
aceptación de entrada; el observador de restaurante conserva capturas de modelo
sin recorrer slots nativos desde la consola.

## Alcance de la verificación

Compilación con las DLL reales, pruebas de métodos de producción y límites
nativos simulados. La nueva suite incluye 60 comprobaciones de descubrimiento,
coexistencia, prioridad de cesta, continuidad entre servicios, migración y cobros.
La batería enfocada añade regresiones de caja, restaurante, ropa, panel y solar.
Estos resultados no certifican rutas, renderizado ni serialización dentro de TS3.

El paquete parte de 0.17.5 y sustituye solamente el ensamblado: los otros 1601
recursos, incluidos modelos, texturas, rigs, animaciones y grafos de mezcla, son
idénticos. Se conserva la implementación aprobada del pago y las escenas actuales.
No se afirma un port completo 1:1: siguen pendientes otras diferencias del informe
funcional, los assets propios del salón y el sistema original del expendedor de
entradas. La entrada horaria y el estilismo usan su implementación anterior.
