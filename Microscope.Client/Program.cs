using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client.Live;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddTransient<IClassroom, SignalRClassroom>();
await builder.Build().RunAsync();
