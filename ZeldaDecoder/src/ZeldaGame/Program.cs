using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ZeldaGame.Engine;
using ZeldaGame.Game;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<ZeldaGame.Components.GameCanvas>("#app");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<GameState>();
builder.Services.AddSingleton<GameLoop>(sp =>
{
    var gameState = sp.GetRequiredService<GameState>();
    return new GameLoop(gameState);
});

var host = builder.Build();

// Import the JS interop module before starting
if (OperatingSystem.IsBrowser())
{
    await JSHost.ImportAsync("GameInterop", "./js/game-interop.js");
}

// Resolve GameLoop to trigger Instance assignment
_ = host.Services.GetRequiredService<GameLoop>();

await host.RunAsync();
