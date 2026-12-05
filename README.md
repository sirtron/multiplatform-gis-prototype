# GIS Prototype (MAUI + MapLibre Native)

Prototipo para validar fluidez de un visor GIS offline en iPad/Android.
Usa un estilo local (`Resources/Raw/offline-style.json`) con GeoJSON inline:
no hace peticiones de red. SOLO datos no sensibles (repo publico).

## Compilar
    dotnet workload install maui
    dotnet build src/GisPrototype -f net8.0-android
    # iOS requiere macOS + Xcode (o el workflow de GitHub Actions)

## Siguientes pasos
1. Cargar un MBTiles local (vectorial/raster) como fuente.
2. Medir FPS y memoria en iPad con datos publicos de tamano realista.
3. Probar terreno 3D (RasterDemSource) con un DEM publico.
