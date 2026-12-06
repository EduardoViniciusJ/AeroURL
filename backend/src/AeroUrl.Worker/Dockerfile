# Build context: the backend folder (see docker-compose.yml at the repository root).

# 1. Build: restore first, so the packages layer is reused while only the code changes.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/AeroUrl.Domain/AeroUrl.Domain.csproj src/AeroUrl.Domain/
COPY src/AeroUrl.Application/AeroUrl.Application.csproj src/AeroUrl.Application/
COPY src/AeroUrl.Infrastructure/AeroUrl.Infrastructure.csproj src/AeroUrl.Infrastructure/
COPY src/AeroUrl.Worker/AeroUrl.Worker.csproj src/AeroUrl.Worker/
RUN dotnet restore src/AeroUrl.Worker/AeroUrl.Worker.csproj

COPY src/ src/
RUN dotnet publish src/AeroUrl.Worker/AeroUrl.Worker.csproj --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

# 2. Worker: minimal image, non-root, no shell. It has no HTTP port.
FROM mcr.microsoft.com/dotnet/runtime:10.0-noble-chiseled AS worker
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AeroUrl.Worker.dll"]
