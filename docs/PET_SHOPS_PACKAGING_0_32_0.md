# Empaquetado de las vitrinas de mascotas 0.32.0

El overlay se construye sobre la copia congelada de la 0.31.4 en `D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/baseline`. El SHA-256 exigido es `b0ae07b4c2fb77966105348f401e402c2aff92fb4efef863b0783fc0543b4e73`.

La auditoría previa encontró 63 recursos de objetos, cuatro de animación y un layout, todos nuevos y sin TGIs duplicados entre manifiestos. Se sustituyen la S3SA y las 23 tablas de idiomas existentes. El resultado esperado contiene 4803 recursos: 68 añadidos, 24 existentes sustituidos y 4711 existentes idénticos byte por byte a la 0.31.4. No se retira ningún recurso anterior.

Secuencia, con las fuentes y pruebas ya congeladas:

```powershell
python project.py compile
python project.py test --suite all
python tools/finalize_pet_shops_0320.py --verify
python tools/package_pet_shops_0320.py
python tools/finalize_pet_shops_0320.py
```

El empaquetador exige el gate de 59 suites vigente, el hash de la DLL compilada y todos los hashes actuales de fuentes. La fase `--verify` ejecuta los verificadores dirigidos de mascotas y congela sus entradas y resultados; el empaquetador rechaza una prueba desactualizada. El nombre histórico del gate `ticket_0_21_2` se conserva como infraestructura de regresión, sin interpretar su campo de versión como la entrega nueva.

El instalador `tools/install_pet_shops_0320.ps1` se ejecuta solamente después de finalizar la candidata. Comprueba que TS3 esté cerrado, verifica el paquete previo exacto y realiza `File.Replace` con copia de seguridad fuera de Mods. Mueve únicamente `scriptCache.package` fuera de Mods cuando existe. No inicia el juego ni modifica partidas. Si hay una candidata, copia pendiente o respaldo previo, el proceso se detiene para conservarlo.

Estos scripts no publican ni actualizan `current_release.json`, `current_resource_lock.json` ni las vistas compartidas. Esa organización se actualiza por separado tras verificar la instalación. Los informes locales comprueban recursos, código y límites nativos simulados; no demuestran renderizado, rutas o persistencia dentro de TS3.
