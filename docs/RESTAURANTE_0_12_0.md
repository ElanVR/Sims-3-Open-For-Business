# Restaurante — candidata 0.12.0

Esta entrega prepara el ciclo de restaurante para probarlo en TS3. Compila con las bibliotecas reales del juego y pasa las pruebas de reglas, coordinación, contabilidad y recursos. **Todavía no se ha ejecutado este restaurante en TS3 y no es un port 1:1 terminado.** La matriz adjunta identifica los detalles pendientes.

La tienda conserva los 433 recursos anteriores que no son el script, incluidos sus modelos, CLIPs y JAZZ. El código de Checkout, CheckoutScene, CheckoutResult, ShoppingBagPosture y TradeAnimationSession sigue siendo el aprobado en 0.11.7.

## Preparación

1. Instala solamente con TS3 cerrado. Conserva una copia de la partida.
2. En el solar propiedad del hogar, registra un negocio de tipo **Restaurante** desde Negocios → Administrar negocios. Un negocio ya registrado puede gestionarse desde su panel. No es necesario usar la caja de la tienda para cobrar comidas.
3. Coloca **Podio de recepción — Abren Negocios**, §200, en **Decoración → Varios**. Usa el modelo nativo del podio de Movida en la facultad, expansión instalada.
4. Coloca **Cocina de restaurante — Abren Negocios**, §2500, en **Electrodomésticos → Cocinas**. Usa un modelo nativo del juego base. Deja espacio para que el chef y el camarero accedan a su frente.
5. Coloca mesas con sillas o barras con taburetes. Cada silla debe estar asociada a un sitio nativo de la mesa y tener su lugar para el plato libre. Una mesa ocupada o reservada no se comparte entre grupos; las barras admiten reserva por taburete.
6. En el podio, **Restaurante → Planificar carta** permite añadir y quitar platos. Confirma con el visto bueno. **Establecer precios de la carta** cambia el precio de nuevos grupos; los grupos ya admitidos conservan su porcentaje.
7. Asigna empleados a **Recepción**, **Camarero** y **Cocina**, convócalos y abre al público. También puedes asignar esas tareas a Sims propietarios con **Trabajar de recepcionista/camarero/en la cocina**. Cada Sim tiene una tarea principal: hacen falta trabajadores distintos para atender varias etapas simultáneamente.

## Flujo a comprobar

Recepción → reserva de mesa → sentarse realmente → elegir comida → tomar pedidos → cocina → recoger el plato preciso de la cocina → servir en el sitio reservado → comer sentado → resolver la cuenta → limpiar → liberar el grupo.

Los NPC eligen entre la carta, incluyendo sus comidas favoritas cuando tienen equivalente. El chef no necesita conocer todas las recetas: una receta demasiado difícil puede quemarse. Los Sims controlados usan **Pedir mesa** en el podio y **Elegir plato** o **Elegir plato para el grupo** al estar sentados. Al terminar, **Pagar cuenta** cobra la mesa a quien paga. Los NPC pagan por comensal al finalizar la visita.

No se cobra al crear o entregar un plato. Los ingredientes se descuentan al servir. Hay descuentos de relación, comidas invitadas, penalizaciones por demora/comida quemada/mal precio y propinas al hogar del camarero. Una cuenta sin fondos se publica como factura nativa en el buzón; el diagnóstico la distingue de un pago de contado.

El cierre al público impide admitir nuevos grupos. Los grupos ya sentados terminan su ciclo si se mantiene el personal. Despedir al personal o abandonar el solar puede cancelar tareas; por eso hay una prueba separada de esos casos.

## Consola y diagnóstico

Abre la consola con **Ctrl + Mayús + C**, escribe un comando y pulsa **Enter**. No hace falta `testingcheatsenabled`.

```text
ofbdine start 3
```

Selecciona un Sim en el solar del restaurante antes de empezar. Este comando observa tres grupos reales con comida, pago de contado y limpieza terminados. No crea clientes, teletransporta Sims ni completa tareas por tiempo. Deja correr a velocidad normal.

```text
ofbdine status
ofbdine dump
ofbdine stop
ofbdine help
```

`status` muestra el progreso. Si un grupo se atasca, usa `dump` inmediatamente; incluye fase, cliente, receta/GUID, silla, slot, plato/parent, acción, razones de salida y cuenta. `stop` escribe el informe y termina la observación.

**PASS** exige tres ciclos observados con pago y limpieza. Una factura, comida caída, comida invitada o salida sin pagar no cuentan como pago exitoso. Un informe con menos ciclos es **INCONCLUSIVE**. El resultado prueba solamente los casos observados.

Después abre **Recoger_diagnostico.cmd** de esta carpeta. Recoge informes recientes del mod y crashes, con límite de 16 MB, sin copiar partidas ni controlar el juego. Indica el ZIP creado en `D:\TS3_Modding_Diagnostics\restaurant_0_12_0`.

## Pruebas después del ciclo básico

- Dos grupos distintos: no deben sentarse en la misma mesa normal.
- Un grupo de dos o tres Sims: recetas y cuentas conservan su cliente y silla.
- Empleados ajenos al hogar, y propietario trabajando de chef o camarero.
- Guardar/cargar esperando mesa, esperando comida y con platos ya servidos.
- Cerrar al público con un grupo sentado; cancelar una acción y dejar reintentar.
- Plato con dificultad superior al chef y cuenta sin fondos.
- Probar una compra de tienda con `ofbtest start 3`, para verificar la integración en el juego además de las regresiones locales.

## Volver a la versión aprobada

Con TS3 cerrado, sustituye el paquete por el de `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.11.7`. Usa la copia de la partida anterior a colocar objetos nuevos: esa versión no conoce las clases nuevas del restaurante.
