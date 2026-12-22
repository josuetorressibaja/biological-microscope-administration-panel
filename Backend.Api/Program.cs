using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using UCR.EB.BioMicroscopeAdmin.Backend.Api;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;
using UCR.EB.BioMicroscopeAdmin.Microscope.Web;

// wwwroot está en .gitignore (se genera en el publish), pero UseStaticFiles
// resuelve su WebRootFileProvider al construir el host: si la carpeta no
// existe en ese momento queda fijo a un NullFileProvider y nunca sirve los
// archivos subidos después, aunque LocalFileStorageService los cree en disco.
Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Botón "Authorize" en Swagger: se pega el accessToken de POST /api/auth/login.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Token obtenido en POST /api/auth/login",
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});
builder.Services.AddCleanArchitectureServices(builder.Configuration);
builder.Services.AddMicroscopeSite();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(x => x.AddDefaultPolicy(p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));
}

var app = builder.Build();

app.UseGlobalExceptionHandler();

// Swagger queda disponible en todos los entornos: documenta la API (los
// endpoints siguen exigiendo token) y la pestaña "Documentación API" del
// frontend enlaza directamente a /swagger.
app.UseSwagger();
app.UseSwaggerUI();

if (app.Environment.IsDevelopment())
{
    app.UseCors();
}

// En desarrollo el frontend consume la API por HTTP; redirigir a HTTPS
// rompe la carga de imágenes en navegadores que no confían en el certificado dev.
// El empaquetado de escritorio (Electron) también corre todo sobre HTTP local
// y define DisableHttpsRedirect para evitar el mismo problema sin certificado.
if (!app.Environment.IsDevelopment() && !builder.Configuration.GetValue<bool>("DisableHttpsRedirect"))
{
    app.UseHttpsRedirection();
}
// Registra los tipos de contenido y la negociación de compresión que Blazor
// WASM necesita para servir archivos como los .dat de ICU, que no tienen un
// content-type reconocido por UseStaticFiles por sí solo.
// Aquí solo aplica al panel, que se publica en wwwroot/admin.
app.UseBlazorFrameworkFiles("/admin");
app.UseStaticFiles();

// El panel usa <base href="/admin/">: sin la barra final, sus rutas no resuelven.
app.Use((context, next) =>
{
    if (context.Request.Path != "/admin") return next(context);
    context.Response.Redirect("/admin/" + context.Request.QueryString);
    return Task.CompletedTask;
});

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();
app.UseAntiforgery(); // Lo exige MapRazorComponents.

app.MapEndpoints();

app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok("ok") : Results.StatusCode(503));

// Una ruta /api desconocida debe devolver 404, no una página.
app.MapFallback("/api/{**path}", () => Results.NotFound());

// El panel (SPA de Blazor WASM) vive en /admin; las rutas que no sean un archivo
// caen en su index.html para que el enrutamiento del lado del cliente funcione.
app.MapFallbackToFile("/admin/{**path:nonfile}", "admin/index.html");

// El microscopio virtual ocupa el resto del sitio.
app.MapStaticAssets();
app.MapMicroscopeSite();

await MigrateDatabaseWithRetryAsync(app);

// Roles y cuentas configuradas en Auth:Admin y Auth:DemoViewer.
using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration, app.Logger);
}

if (app.Services.GetRequiredService<JwtSettings>().KeyWasGenerated)
{
    app.Logger.LogWarning("Jwt:Key is not set; using a random key. Sessions will end whenever the app restarts.");
}

// Para la demo pública: carga una colección de ejemplo si la base está vacía.
if (app.Configuration.GetValue<bool>("SeedDemoData"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var storage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
    if (await DemoDataSeeder.SeedAsync(db, storage))
        app.Logger.LogInformation("Seeded demo data into an empty database");
    // Sin un bucket, un redespliegue borra los archivos pero no la base de datos.
    else if (await DemoDataSeeder.RestoreLostImagesAsync(db, storage) is > 0 and var restored)
        app.Logger.LogInformation("Restored {Count} demo images missing from storage", restored);
}

await app.RunAsync();

static async Task MigrateDatabaseWithRetryAsync(WebApplication app, int maxAttempts = 30, int delayMs = 2000)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            logger.LogWarning(ex, "Database not ready yet (attempt {Attempt}/{MaxAttempts}); retrying in {DelayMs}ms",
                attempt, maxAttempts, delayMs);
            await Task.Delay(delayMs);
        }
    }
}

public partial class Program {}
