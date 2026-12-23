# Peluquería: apariencia y continuidad de las poses — 0.28.10

## Evidencia observada en 0.28.9

El dump se copió automáticamente antes de que el juego lo sobrescribiera:
`D:/TS3_Modding_Build/OFB/salon_staff_0_28_10/live_logs/`.
El informe completo termina en `07-07-41__25E68FB4_d3d1fd36f3.xml`.

El empleado 232 completa varios servicios. Los clientes 394 y 307 llegan a
Start1, Start2 y Loop, pero salen sin completar al entrar en
`Appearance selection`. No aparece apertura del editor ni error de la
escena. Este patrón corresponde al rechazo silencioso de `Begin` cuando
la validación de edición devuelve falso. El dump anterior no registra cuál
de sus condiciones concretas rechazó a cada cliente.

Los intentos anteriores de 378 y 184 terminan en `Route stylist`; son otra
frontera. Se añade un registro explícito al fallo de ruta. No se atribuyen
todos los abortos al mantenimiento del empleado: este conserva sus reservas
y completa otras atenciones en el mismo registro.

El vídeo `2026-10-26 07-23-14.mkv` muestra un servicio terminado, con entrada
y salida continuas, pero contiene tres pulsos durante el trabajo:

| Fotogramas, desde cero | Tiempo | Observación |
| --- | --- | --- |
| 554–564 | 18,467–18,800 s | Ambos vuelven a su postura de pie; retoman en 565 |
| 627–641 | 20,900–21,367 s | Se repite el salto; retoman en 642 |
| 701–706 | 23,367–23,533 s | Tercer salto; retoman en 707 |

Se revisó la secuencia de 1437 fotogramas con hojas consecutivas y las
transiciones individuales. La auditoría y los hashes están en
`research/video_review/review.json` dentro de la etapa.

## Validación de apariencia

Makee1007 de TS2 permite terminar un éxito autónomo sin invocar Change
Appearance. El mod aplicaba a esa rama las restricciones del editor de TS3:
atuendo de maternidad, transformación, cambio de ropa deshabilitado o
atuendo no editable podían cancelar un servicio que no iba a editarlo.

Ahora `ServiceEligible` valida la identidad básica. `Eligible` conserva los
requisitos de edición. El éxito autónomo utiliza una transacción sin
snapshot: no lee ni copia colores, no crea atuendos, no modifica guardarropas
y no restaura metadatos que no capturó. La selección controlada y el fallo
que genera una apariencia siguen requiriendo edición válida; no se simula
un cambio de aspecto para salvar esos casos.

La admisión rechaza bots y clientes sin Household antes de encolar o
reservar el servicio. Los proveedores NPC con Household siguen disponibles
en negocios públicos y privados. Los rechazos de apariencia incluyen
cliente, rama y motivo en `SALON_APPEARANCE_REJECT`.

## Continuidad de la animación

Los veinte CLIP corporales actuales coinciden con la corrección 0.28.2.
La reconstrucción contra los ANIM originales no encuentra otro giro ni
doble descuento del centro: el error horizontal máximo de la raíz del
estilista es 2,42 mm y el de sus manos durante trabajo es 2,79 mm. Son
comparaciones de recursos; no miden el render del juego.

La diferencia relevante con la escena nativa TattooChair es la prioridad:
el salón adquiría el controlador por defecto y forzaba Normal 10000 en sus
Play. TattooChair adquiere NormalPlus 15000 y sus Play corporales heredan
esa prioridad. Ambos grafos ya contienen HoldAllPoses.

La candidata adquiere NormalPlus y retira únicamente OverridePriority de
los Play de `x/y` en los dos JAZZ del salón: 36 bytes en total. Las demás
pistas, tiempos, transiciones, objetos, entradas, salida e aislamiento de
bridges se conservan. No se destruye el controlador Standing del juego.

El vídeo prueba los pulsos, y la auditoría prueba la diferencia de contrato.
La eliminación de esos pulsos requiere comprobar la candidata en TS3;
los lectores y replays gestionados no ejecutan la mezcla de poses C++.

Las trazas `SALON_POSE` observan posición, dirección, slot esperado,
controlador Standing y estado nativo antes de entrar y tras cada fase.
Son lecturas: no mueven ni giran a los participantes.

## Verificación y paquete

- 342 comprobaciones de elegibilidad y 379 transaccionales; seis negativos.
- 78 comprobaciones de admisión; tres negativos.
- 90 de ciclo de escena y 12 replays del método gestionado nativo.
- Dos JAZZ contrastados con lector independiente; cuatro negativos.
- Regresiones de consideración, espera, ofertas, cobro y empleados.
- Las 59 suites generales aprobadas con la DLL 0.28.10.0.

El paquete contiene 4161 recursos. Cambian la DLL y dos JAZZ; los otros
4158 se comparan byte por byte con 0.28.9. Los 667 CLIP permanecen idénticos,
incluidos eventos y muestras. La instalación guarda el paquete anterior
y la caché de scripts, exige TS3 cerrado y no modifica partidas.

Para comprobarlo: solicitar un servicio a un empleado y a un proveedor
de un solar público, observar las tres transiciones indicadas y verificar
la finalización y el cobro. Si falla, `ofbcloth dump` conserva las nuevas
razones y poses junto al historial del salón.
