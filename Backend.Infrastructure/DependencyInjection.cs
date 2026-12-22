using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Services;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Identity;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Repositories;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Imaging;
using UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Services.Storage;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure;

/// <summary>Provides extension methods for configuring dependency injection in the infrastructure layer.</summary>
public static class DependencyInjection
{
    /// <summary>Registers infrastructure layer services into the dependency injection container.</summary>
    public static IServiceCollection AddInfrastructureLayerServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(opts =>
            opts.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IGroupRepository, EfGroupRepository>();
        services.AddScoped<IBoxRepository, EfBoxRepository>();
        services.AddScoped<ISlideRepository, EfSlideRepository>();
        services.AddScoped<IImageRepository, EfImageRepository>();
        services.AddScoped<IAnnotationRepository, EfAnnotationRepository>();
        services.AddScoped<IUsageRepository, EfUsageRepository>();

        services.AddScoped<IPendingFileDeletionRepository, EfPendingFileDeletionRepository>();

        // Cloudflare R2 (or any S3-compatible bucket) when Storage:S3 is configured; local disk otherwise.
        if (S3StorageSettings.FromConfiguration(configuration) is { } s3)
            services.AddSingleton<IFileStorageService>(_ => new S3FileStorageService(s3));
        else
            services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        services.AddSingleton<ImageProcessor>();
        services.AddSingleton<ImageWorkerSignal>();
        services.AddSingleton<IImageWorkerSignal>(sp => sp.GetRequiredService<ImageWorkerSignal>());
        services.AddHostedService<ImageWorker>();

        services.AddIdentityAndJwt(configuration);
        return services;
    }

    private static IServiceCollection AddIdentityAndJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityCore<IdentityUser>(IdentityConfiguration.Configure)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        var jwt = JwtSettings.FromConfiguration(configuration);
        services.AddSingleton(jwt);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<JwtTokenGenerator>();
        services.AddSingleton<IMediaTokenService, MediaTokenService>();
        services.AddScoped<IAuthService, IdentityAuthService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = JwtTokenGenerator.ValidationParameters(jwt);
            });

        return services;
    }
}
