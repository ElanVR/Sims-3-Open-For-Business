# Productos terminados sobre las mesas — 0.35.12

Las acciones de jugar, girar o desplegar robots exigen retirar el producto de la mesa. WorkbenchPlay rechaza Parent is OFBWorkbench; WorkbenchTwirl y WorkbenchRobotWorker exigen Parent == null. Market.CanMark también excluye los productos aún vinculados a la mesa para evitar vender o reponer un encargo desde dos sistemas simultáneos. Estas restricciones no se eliminan.

Faltaba el acceso del producto terminado a «Vender por…». En los recursos originales EP3, el ladrillo 7FDDC673:102B comprueba el contenedor mediante CT - Sell TEST y 102C envía la interacción al banco. La caja sorpresa 7FE1FE8A:201A/201B hace lo mismo. El producto no necesita llevarse al suelo para esa venta directa. El mod ya tenía vender/guardar en la mesa, pero no el acceso a vender al pulsar el producto.

WorkbenchArtifact añade dinámicamente esa orden al menú del producto terminado y conserva el menú nativo. Usa WorkbenchInteraction.Definition y la propia mesa como destino: mantiene permisos del pagador, precio localizado, ruta y transacción existentes. ExpectedOutput exige que siga siendo exactamente la misma unidad al ejecutar; retirar o sustituir la unidad invalida una orden ya encolada. No persiste definiciones ni duplica entradas al abrir el menú repetidamente. La interacción del cuerpo de un robot ya remite a su base y hereda este menú.

Se conservan los textos originales ya empaquetados para los 23 idiomas. No cambian modelos, clips, ranuras ni el anclaje fijo 0.35.11. Guardar en inventario sigue disponible al pulsar la mesa; usar el juguete o encender el robot requiere colocarlo primero.

Verificación: el gate03512 ejecuta el nuevo código real de menú en todos los 18 productos y contextos inválidos, con fronteras de permisos y menú nativo simuladas y cuatro controles negativos. La conexión del override y la comprobación de identidad se verifican como contratos de fuente. Las pruebas de producción/inventario y las 59 suites complementan el gate. No se ha ejecutado TS3; la aparición visual del menú y la navegación requieren validación en partida.

Entrega: candidata 0.35.12 instalada con TS3 cerrado. Paquete de 6989 recursos: solo S3SA/DLL sustituido; los otros 6988 recursos idénticos tras lectura completa. SHA256: `11ea89737a33b6a520e20dbb163507dee695876f1ca4ab3a65cc7952268caa26`. Se conserva la entrega 0.35.11 como respaldo; no se modifica ninguna partida.
