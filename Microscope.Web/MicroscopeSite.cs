using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Microscope.Client;
using UCR.EB.BioMicroscopeAdmin.Microscope.Web.Pages;

namespace UCR.EB.BioMicroscopeAdmin.Microscope.Web;

/// <summary>The public virtual microscope: server-rendered pages with a WebAssembly viewer.</summary>
public static class MicroscopeSite
{
    public static IServiceCollection AddMicroscopeSite(this IServiceCollection services)
    {
        services.AddRazorComponents().AddInteractiveWebAssemblyComponents();
        return services;
    }

    public static IEndpointRouteBuilder MapMicroscopeSite(this IEndpointRouteBuilder app)
    {
        app.MapRazorComponents<App>()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(typeof(MicroscopeViewer).Assembly);

        // Any other address that isn't a file.
        app.MapFallback(() => new RazorComponentResult<NotFoundPage> { StatusCode = StatusCodes.Status404NotFound });
        return app;
    }
}
