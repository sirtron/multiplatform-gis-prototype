using System.Net.Http;
using GisPrototype.Services;
using GisPrototype.ViewModels;
using MapLibreNative.Maui.Handlers;
#if DEBUG && MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif

namespace GisPrototype;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler(typeof(MapLibreMap), typeof(MapLibreMapHandler));
            });
        builder.Services.AddSingleton(new HttpClient
        {
            BaseAddress = new Uri("https://api.open-meteo.com/"),
            Timeout = TimeSpan.FromSeconds(20)
        });
        builder.Services.AddSingleton<IElevationProfileService, OpenMeteoElevationProfileService>();
        builder.Services.AddSingleton<MainPageViewModel>();
        builder.Services.AddSingleton<MainPage>();
#if DEBUG && MAUI_DEVFLOW
        builder.AddMauiDevFlowAgent();
#endif
        return builder.Build();
    }
}
