# Imagen única para el despliegue web: Backend.Api sirve la API REST, el
# microscopio virtual y, en /admin, el panel desde el mismo origen (igual que el empaquetado de
# escritorio, pero en Linux y sin Electron).

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Frontend/UCR.EB.BioMicroscopeAdmin.Frontend.csproj -c Release -o /out/frontend \
 && dotnet publish Backend.Api/UCR.EB.BioMicroscopeAdmin.Backend.Api.csproj -c Release -o /out/backend \
    -p:ServerRuntime=linux-$(dpkg --print-architecture | sed s/amd64/x64/)

# El frontend publicado apunta por defecto a localhost; con ApiBaseUrl vacío
# usa el mismo origen que lo sirve. Se borran las versiones precomprimidas
# para que no se sirva el appsettings viejo.
RUN echo '{ "ApiBaseUrl": "" }' > /out/frontend/wwwroot/appsettings.json \
 && rm -f /out/frontend/wwwroot/appsettings.json.br /out/frontend/wwwroot/appsettings.json.gz \
 && mkdir -p /out/backend/wwwroot/uploads /out/backend/wwwroot/admin \
 && cp -r /out/frontend/wwwroot/. /out/backend/wwwroot/admin/

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build --chown=app:app /out/backend .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DisableHttpsRedirect=true

EXPOSE 8080
USER app
VOLUME /app/wwwroot/uploads
ENTRYPOINT ["dotnet", "UCR.EB.BioMicroscopeAdmin.Backend.Api.dll"]
