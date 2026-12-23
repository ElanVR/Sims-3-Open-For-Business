# Restaurante 0.36.13 — el camarero ya no baja la bandeja entre recoger y llevar

## Qué se corrige
Al recoger la bandeja con la campana, el camarero bajaba la mano hasta la cadera antes de echar a andar hacia la mesa.

El banco de pruebas en el juego (`docs/BANCO_DE_PRUEBAS_TS3.md`) mostró además que con 0.36.12 la bandeja iba a la altura de la cadera **durante todo el trayecto**.

Con 0.36.13 la mano se queda arriba desde el último cuadro de la animación de recoger, también al girarse y al caminar. Así es como se ve en TS2.

![antes y después](../previews/recoger_llevar_03613.png)

En la imagen, la fila de arriba es 0.36.12 (ejecución `20261202_103238`) y la de abajo es 0.36.13 (ejecución `20261202_113656`). Los tiempos se cuentan desde el final de la animación de recoger.

## Causa
- La animación original de recoger termina ya en la pose de llevar.
- 0.36.12 entraba el *overlay* nativo de llevar en ese último cuadro, antes del puente a `standing_idle`. Ese orden era correcto.
- Al cerrar la escena, su controlador (`StateMachineClient`) se reiniciaba con `Reset()` antes de liberarse, y ese reinicio cancelaba también el *overlay* de llevar recién entrado.

## Cambio
- La escena de recoger conserva el traspaso de 0.36.12.
- Al cerrar, libera su controlador **sin `Reset()`** cuando ha dejado al camarero llevando la bandeja (`RestaurantScene.KeepCarry`).
- Las demás escenas siguen reiniciando su controlador igual que antes.
- Si el *overlay* no llega a entrar, la recogida falla igual que antes y el controlador sí se reinicia.
- `RestaurantTrayCarry.Place` separa de `Enter` el paso de «bandeja visible en la mano derecha». `Hold` vuelve a ser idempotente.

Solo cambian `RestaurantServiceScenes.cs` y la versión en `Bootstrap.cs`. El paquete sustituye únicamente la DLL; los demás recursos de 0.36.12 quedan idénticos byte a byte.

## Variantes probadas en el juego (banco de pruebas, mundo limpio)
| Ejecución | Variante | Resultado |
|---|---|---|
| 20261202_103238 | 0.36.12 instalada | bandeja en la cadera todo el trayecto |
| 20261202_104255 | volver a pedir el estado `Carry` tras el puente | sin efecto |
| 20261202_111150 | renovar el carry después de cerrar la escena | brazo arriba al caminar, pero baja ~0,75 s |
| 20261202_112232 | entrar el carry después del puente | el propio puente baja el brazo ~2,3 s |
| **20261202_113656** | **carry antes del puente + cierre sin `Reset()`** | **sin bajada; bandeja arriba hasta soltarla** |

## Verificación
- 59 suites locales: PASS. Las pruebas nuevas comprueban que el controlador de recoger se libera sin `Reset()` cuando hay carry y con `Reset()` cuando no lo hay.
- Banco de pruebas en TS3, secuencia recoger → llevar → caminar → soltar: PASS, sin excepciones.

## Pendiente
Validarlo en un restaurante real, con clientes, mesas y personal asignado.

## Respaldo
Para volver atrás, usa 0.36.12: `D:\TS3_Modding_Releases\Abren_Negocios_TS3_0.36.12\Elanvr_OpenForBusiness_TS3.package`.
