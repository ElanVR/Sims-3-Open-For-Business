# Materiales

`native_materials.json`, cuando existe, es una lectura de los MATD del modelo verificado, no una fuente que el juego cargue. Los MATD reales siguen dentro de MODL/MLOD. `source/` contiene propiedades originales disponibles y `compositors/` las recetas exportadas. Los objetos que heredan modelos del juego pueden no tener un modelo o material propio dentro del paquete.
