# GIS Prototype (MAUI + MapLibre Native)

Prototipo para validar fluidez de un visor GIS offline en iPad/Android.
Usa un estilo local (`Resources/Raw/offline-style.json`) con GeoJSON inline:
no hace peticiones de red. SOLO datos no sensibles (repo publico).

## Perfil vertical

Selecciona **Dibujar perfil** en la barra y haz clic en dos puntos del mapa. La
línea se dibuja sobre MapLibre y el panel del perfil se acopla a la derecha,
mostrando la distancia y las coordenadas de inicio y fin. El estilo offline
actual no contiene un DEM ni datos de elevación, por lo que el gráfico indica
que la elevación no está disponible en vez de mostrar valores inventados.
Para obtener una curva de elevación real hay que añadir una fuente DEM local.

## Compilar
    dotnet workload install maui
    dotnet build src/GisPrototype -f net8.0-android
    # iOS requiere macOS + Xcode (o el workflow de GitHub Actions)

## Siguientes pasos
1. Cargar un MBTiles local (vectorial/raster) como fuente.
2. Medir FPS y memoria en iPad con datos publicos de tamano realista.
3. Probar terreno 3D (RasterDemSource) con un DEM publico.
