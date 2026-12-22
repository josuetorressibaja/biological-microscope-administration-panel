// Todo el sistema para desarrollo con un solo comando: dotnet run --project AppHost
// Solo necesita Docker. El panel de Aspire muestra trazas, métricas y registros de todo.

var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithImageTag("17")
    .WithDataVolume("biomicroscope-aspire-pgdata")
    .AddDatabase("DefaultConnection", "biomicroscope_admin");

// En producción es Cloudflare R2; MinIO habla el mismo protocolo. Una carpeta en /data es un bucket.
const string bucket = "slides", storageUser = "biomicroscope", storagePassword = "local-development-only";
var storage = builder.AddContainer("storage", "pgsty/minio", "RELEASE.2026-08-04T00-00-00Z")
    .WithEntrypoint("sh")
    .WithArgs("-c", $"mkdir -p /data/{bucket} && exec minio server /data --console-address :9001")
    .WithEnvironment("MINIO_ROOT_USER", storageUser)
    .WithEnvironment("MINIO_ROOT_PASSWORD", storagePassword)
    .WithVolume("biomicroscope-aspire-storage", "/data")
    .WithHttpEndpoint(targetPort: 9000, name: "s3")
    .WithHttpEndpoint(targetPort: 9001, name: "console")
    .WithHttpHealthCheck("/minio/health/live", endpointName: "s3");

// Sirve la API y el microscopio, y procesa las imágenes en segundo plano.
var api = builder.AddProject<Projects.UCR_EB_BioMicroscopeAdmin_Backend_Api>("api", launchProfileName: "http")
    .WithReference(database)
    .WithEnvironment("Storage__S3__ServiceUrl", storage.GetEndpoint("s3"))
    .WithEnvironment("Storage__S3__Bucket", bucket)
    .WithEnvironment("Storage__S3__AccessKey", storageUser)
    .WithEnvironment("Storage__S3__SecretKey", storagePassword)
    .WithEnvironment("SeedDemoData", "true")
    .WithHttpHealthCheck("/health")
    .WaitFor(database)
    .WaitFor(storage);

// En desarrollo el panel corre aparte, con recarga en caliente; en producción lo sirve la API en /admin.
builder.AddProject<Projects.UCR_EB_BioMicroscopeAdmin_Frontend>("panel", launchProfileName: "http")
    .WaitFor(api);

builder.Build().Run();
