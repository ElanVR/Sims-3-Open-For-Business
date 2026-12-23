# Pago 0.11.7 candidata — revisión de la prueba real 0.11.6

## Qué ocurrió en la prueba enviada

ZIP: `D:/TS3_Modding_Diagnostics/manual_0_11_6/20261011_122037_464.zip`.
Informe: `ScriptError_DESKTOP-IS2B3T7__10-11-2026__12-19-58__DEF8D027.xml`.

- Lisa Bunch (169): un cobro de §81 y limpieza completa de ambos roles. No se observaron los eventos 201/202 del billete del cliente. `originalGoodsTransferred=False`.
- Dorie Hart (224): su primera animación llegó a Money, pero apareció `HigherPriorityNext` antes del cobro. No se le cobró. Los dos siguientes intentos fallaron en la ruta; el Sim ya se había desplazado fuera de la tienda. No se registró la acción que añadió esa prioridad, por lo que no se puede atribuir a una interacción concreta.
- Fiona McIrish (306): un cobro de §81 y limpieza completa. La petición Money regresó en 0,533 minutos de simulación; los cuatro eventos del dinero llegaron después de solicitar Exit. `originalGoodsTransferred=False`.
- Resultado global: FAIL; 5 intentos, 2 cobros, 5 limpiezas, objetivo 3 cobros válidos. No es una prueba superada.
- Los archivos xcpt incluidos son del cierre de las 09:07, anterior a esta ejecución. No demuestran un nuevo crash de 0.11.6.

## Hallazgos y cambios

### Prioridad del cliente

El método nativo `InteractionQueue.RemoveLowerPriorityInteractions` añade `HigherPriorityNext` cuando se inserta una acción de mayor prioridad. Cancelar posteriormente la acción competidora no retira ese motivo de salida.

Los clientes no seleccionables que están reservados por la situación comercial reciben ahora `CriticalNPCBehavior`, como el receptor cajero. Se mantiene `UserDirected` para Sims seleccionables y visitas sin esa reserva. Emergencias de prioridad superior y cancelaciones explícitas siguen interrumpiendo sin cobrar. El diagnóstico incluye tipo y prioridad de la acción actual y hasta cuatro acciones pendientes.

### Inventario original antes del dinero

El método nativo `Inventory.TryToMove` acaba en `TryToAdd(testPurge:true)`. `AddInternal` destruye objetos ordinarios si el propietario es un Sim con `IsNPC`, y aun así `TryToAdd` puede devolver true.

El cobro usa ahora el inventario familiar autenticado de ese cliente cuando acepta el objeto. Para objetos que sólo acepta el inventario personal, usa la entrada nativa `TryToAddTemporary`, que conserva `CanAdd` y desactiva la purga NPC. Comprueba `Contains` sobre cada referencia original y `HasBeenDestroyed` antes de mover los fondos. Se mantienen la compensación del traslado parcial, la identidad de cesta/recibo y el cobro único.

También había un posible falso negativo del diagnóstico: `ParentInventory` no identifica un objeto fuera del mundo sin `ItemComp` simplemente porque esté en el inventario familiar. Ahora el informe comprueba la pertenencia exacta a los contenedores personales/familiares, verifica el hogar propietario y registra la identidad del producto. El ZIP antiguo no contiene información suficiente para distinguir purga real y falso negativo para cada mercancía concreta.

### Un único dueño de la coreografía

La versión anterior trataba las fases como estados bilaterales de una interacción social y solicitaba cada fase una vez para x y otra para y. Los CLIP porteados son movimientos no sociales con actores de objetos adicionales.

La implementación nativa `TattooChair.GiveTattoo.Run` vincula dos Sims, la silla y accesorios a un controlador, entra ambos Sims y llama una sola vez a `AnimateSim` por fase. Su JAZZ tiene `UnilateralActor` y sus fases de dos Sims/objetos no tienen `Synchronized`.

Se aplica ese contrato a los cuatro JAZZ privados de pago: una petición bloqueante para x ejecuta las raíces paralelas x/y/caja/billetes. Todos conservan igual duración, velocidad y prioridad. Sólo cambian el bit UnilateralActor del grafo y el bit Synchronized de cuatro estados por grafo. Se conservan literalmente CLIP, modelos, rigs, texturas, offsets, eventos del billete y transiciones. Se mantiene el protocolo maestro/receptor de BuyWithRegister recuperado de 0.9.6.

La evidencia de la escena se toma después de Reset/Dispose, para incluir los eventos que TS3 haya drenado durante la salida. Los eventos visuales del billete siguen siendo diagnóstico y presentación; no sustituyen la validación de las mercancías ni autorizan por sí solos el dinero.

## Verificación y límite

34 suites fuera del juego: compilación contra DLL de TS3; 534 comprobaciones de las clases de pago con dos roles programados; 113 de flujo de mercancías; 15 de pertenencia exacta en el diagnóstico; 353 de grafos/CLIP empaquetados; 50 de auditoría de fuentes nativas; restantes reglas, persistencia, bolsa, UI, colas y empleados.

La auditoría de los JAZZ compara el código/grafo nativo de tatuajes, las raíces de los cinco actores, sus relojes y los únicos bytes autorizados para cambiar. Los dobles de los tests no ejecutan el planificador CPP, las rutas ni el render de TS3. **0.11.7 sigue siendo una candidata sin validación en el juego.**

Fuentes locales: `research/customer_audit/NativeInventory.cs`, `research/animations/StateMachineClient.cs`, `research/object_clone/ShoppingRegister.cs` y los `NativeTattooChair.cs`/`Native_tattoochairreal.jazz` en `D:/TS3_Modding_Diagnostics/comparison_0_9_6_to_0_11_5`.
