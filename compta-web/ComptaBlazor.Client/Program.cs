using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ComptaBlazor.Client.Services;
using ComptaBlazor.Shared;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IDatabaseService, ClientDatabaseService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<TextService>();

await builder.Build().RunAsync();
