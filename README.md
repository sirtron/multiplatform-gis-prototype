# GIS Prototype (MAUI + MapLibre Native)

Prototipo para validar fluidez de un visor GIS en iPad/Android.
Usa un estilo local (`Resources/Raw/offline-style.json`) con GeoJSON inline,
sin teselas externas. La consulta del perfil vertical requiere conexion y envia
coordenadas muestreadas a Open-Meteo.

## Arquitectura

Las pantallas nuevas y las refactorizaciones de interfaz deben seguir MVVM.
Consulta las [guias MVVM](docs/MVVM_GUIDELINES.md) para ver las convenciones del
repositorio.

## Perfil vertical

Selecciona **Dibujar perfil** en la barra y haz clic en dos puntos del mapa. La
linea se dibuja sobre MapLibre y el panel del perfil se acopla a la derecha,
mostrando distancia, coordenadas y elevacion muestreada. La
[Elevation API de Open-Meteo](https://open-meteo.com/en/docs/elevation-api)
utiliza el DEM global Copernicus GLO-90 (resolucion de 90 m). Se consultan hasta
100 puntos por perfil; perfiles largos se representan con ese limite de
muestras. La interfaz atribuye los datos a Copernicus y Open-Meteo e informa al
usuario de que se envian coordenadas muestreadas a `api.open-meteo.com`.
Consulta los terminos de Open-Meteo antes de usar este endpoint comercialmente.

## Compilar
    dotnet workload install maui
    dotnet build src/GisPrototype -f net10.0-windows10.0.19041
    dotnet build src/GisPrototype -f net10.0-ios26.0
    # iOS requiere macOS + Xcode (o el workflow de GitHub Actions)

## Siguientes pasos
1. Cargar un MBTiles local (vectorial/raster) como fuente.
2. Medir FPS y memoria en iPad con datos publicos de tamano realista.
3. Probar terreno 3D (RasterDemSource) con un DEM publico.

## Testing

Pruebas unitarias con xUnit, Moq, AutoFixture y FluentAssertions.
Consulta las [guias de testing](docs/TESTING_GUIDELINES.md) para convenciones y patrones.

Ejecutar pruebas:
```bash
dotnet test tests/GisPrototype.Tests/GisPrototype.Tests.csproj
```
