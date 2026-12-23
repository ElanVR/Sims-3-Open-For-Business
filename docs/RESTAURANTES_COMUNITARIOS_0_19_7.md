# 0.19.7 — personal en restaurantes comunitarios sin propietario

## Funcionamiento

- Se detectan automáticamente los solares comunitarios sin propietario con podio y cocina de restaurante del mod. No necesitan una caja registradora ni que una familia registre el negocio.
- Al haber visitantes, se contrata un recepcionista, un camarero y un cocinero por cocina. El restaurante debe tener mesas/sillas y una carta válidas para asignar el personal.
- Los empleados pertenecen al hogar NPC, no cobran salarios a una familia y usan el flujo existente de recepción, pedidos, cocina, servicio, cuenta y limpieza. El cocinero generado comienza con cocina 7.
- Los empleados guardados se reutilizan. Los que aún no están instanciados al cargar reaparecen en el solar de trabajo; el hogar NPC no tiene una vivienda de origen.
- Un solar con ropa y restaurante comparte un negocio y una sesión, con puestos de trabajo independientes. Los camareros, recepcionistas y cocineros no cuentan como cajeros.
- Solo los restaurantes públicos con visitantes o clientes pendientes reclutan comensales. Las tiendas comunitarias de ropa mantienen su política anterior.
- La propiedad por cualquier familia excluye la contratación automática. Los negocios privados y los negocios comunitarios de una familia conservan sus empleados y reglas.

La contratación se ejecuta en una tarea diferida del simulador. Revalida el mundo, el negocio, la propiedad y los puestos tras crear un Sim. La retirada del mod, una compra del solar o una salida de mundo invalidan las tareas pendientes.

## Verificación local

La nueva suite ejecuta los métodos productivos de descubrimiento y contratación con las fronteras nativas simuladas. Cubre restaurante sin percheros/caja, establecimiento mixto, recuento por puesto, segunda cocina, reutilización al cargar, empleado ausente, fallos de generación, cambios de propiedad, retirada y cambio de mundo durante la creación. La suite mixta ejecuta el despachador productivo y contrasta las políticas de llegada de clientes.

Se conserva el paquete 0.19.6 como referencia. Este paquete sustituye únicamente el script y comprueba por lectura independiente que todos los demás recursos coinciden byte a byte: modelos, rigs, animaciones, texturas e interfaz.

Estas pruebas no ejecutan TS3. La creación nativa, las rutas y el ciclo completo de comida requieren una prueba en el juego.

## Comprobación en TS3

1. Visita un solar comunitario sin propietario con podio, cocina del mod y mesas con sillas y espacio para platos. Deja correr unos minutos de simulación para el mantenimiento y la llegada del personal.
2. Comprueba que el recepcionista atiende el podio y el cocinero la cocina. Pide mesa y comprueba pedido, servicio por el camarero, comida, cuenta y limpieza.
3. Guarda/carga y comprueba que se reutiliza el personal.
4. En un solar mixto, comprueba una compra de ropa con cajero y una comida. Contrasta también tu restaurante privado habitual.

Diagnóstico: `ofbdine start 3` observa tres grupos reales; `ofbdine status` muestra su estado y `ofbdine dump` captura el estado actual. Cierra la consola y deja correr la simulación para procesarlos. El registro incorpora `PUBLIC_BUSINESS_READY` y `PUBLIC_COMMUNITY_STAFF` con solar, puesto e identificador de Sim. Usa `Recoger_diagnostico.cmd` si el flujo falla.
