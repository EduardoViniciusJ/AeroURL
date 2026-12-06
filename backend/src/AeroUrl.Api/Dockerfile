# Build context: the backend folder (see docker-compose.yml at the repository root).
# Targets: "api" (default, the web Api) and "migrations" (applies the EF Core migrations once and exits).

# 1. Build: restore first, so the packages layer is reused while only the code changes.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/AeroUrl.Domain/AeroUrl.Domain.csproj src/AeroUrl.Domain/
COPY src/AeroUrl.Application/AeroUrl.Application.csproj src/AeroUrl.Application/
COPY src/AeroUrl.Infrastructure/AeroUrl.Infrastructure.csproj src/AeroUrl.Infrastructure/
COPY src/AeroUrl.Api/AeroUrl.Api.csproj src/AeroUrl.Api/
RUN dotnet restore src/AeroUrl.Api/AeroUrl.Api.csproj

COPY src/ src/
RUN dotnet publish src/AeroUrl.Api/AeroUrl.Api.csproj --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

# 2. Migration bundle: one executable that only applies the migrations (uses DesignTimeDbContextFactory).
FROM build AS bundle
RUN dotnet tool install --global dotnet-ef --version 10.0.15
ENV PATH="${PATH}:/root/.dotnet/tools"
# Creating the bundle only needs the provider, not a database: the placeholder is never connected to.
# The real connection comes from ConnectionStrings__Postgres when the bundle runs.
RUN ConnectionStrings__Postgres="Host=build-placeholder" dotnet ef migrations bundle --project src/AeroUrl.Infrastructure --startup-project src/AeroUrl.Api --configuration Release --output /app/efbundle

# 3. Migrations: minimal image, non-root, no shell. Needs only ConnectionStrings__Postgres.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS migrations
WORKDIR /app
COPY --from=bundle /app/efbundle .
ENTRYPOINT ["./efbundle"]

# 4. Api: chiseled "extra" keeps ICU and time zones (international domain names in redirects), still non-root and without shell.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS api
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "AeroUrl.Api.dll"]
