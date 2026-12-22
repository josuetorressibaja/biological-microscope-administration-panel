using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using UCR.EB.BioMicroscopeAdmin.Frontend;
using UCR.EB.BioMicroscopeAdmin.Frontend.DependencyInjection;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Si ApiBaseUrl viene vacío (despliegue web en un solo contenedor), la API
// vive en la raíz del mismo origen que sirve la SPA (en /admin). Se escribe de vuelta en la
// configuración para que las páginas que arman URLs (Swagger, imágenes)
// usen el mismo valor resuelto.
var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    apiBaseUrl = new Uri(builder.HostEnvironment.BaseAddress).GetLeftPart(UriPartial.Authority) + "/";
    builder.Configuration["ApiBaseUrl"] = apiBaseUrl;
}

builder.Services.AddMudServices();
builder.Services.AddFrontendServices(apiBaseUrl);

await builder.Build().RunAsync();
