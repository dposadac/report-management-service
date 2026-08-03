# =============================================================================
# Imagen de Kanban.Api. Build multi-stage sobre .NET 8.
#
# Se compila el .csproj directamente y NO la solucion .slnx, que exigiria un SDK
# mas moderno. El TFM es net8.0 en ambos casos, asi que el contenedor corre .NET 8
# exactamente como manda la constitucion. Por eso global.json queda excluido en
# .dockerignore: solo sirve para el flujo local con .slnx.
#
# Contexto de build: la RAIZ del repositorio (no src/), porque hacen falta
# Directory.Packages.props, Directory.Build.props, .editorconfig, stylecop.json y
# db/scripts/ (que viajan embebidos en Kanban.Infrastructure).
# =============================================================================

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source

# Primero solo los archivos que definen dependencias: si no cambian, Docker
# reutiliza la capa de restore.
COPY Directory.Packages.props Directory.Build.props .editorconfig stylecop.json ./
COPY src/Kanban.Domain/Kanban.Domain.csproj                 src/Kanban.Domain/
COPY src/Kanban.Application/Kanban.Application.csproj       src/Kanban.Application/
COPY src/Kanban.Infrastructure/Kanban.Infrastructure.csproj src/Kanban.Infrastructure/
COPY src/Kanban.Api/Kanban.Api.csproj                       src/Kanban.Api/
RUN dotnet restore src/Kanban.Api/Kanban.Api.csproj

# Ahora el codigo y los scripts SQL.
COPY src/ src/
COPY db/ db/

RUN dotnet publish src/Kanban.Api/Kanban.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Usuario sin privilegios: el contenedor no necesita root para servir HTTP.
RUN adduser --disabled-password --gecos "" --uid 10001 flowboard
USER flowboard

COPY --from=build --chown=flowboard:flowboard /app/publish .

EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

ENTRYPOINT ["dotnet", "Kanban.Api.dll"]
