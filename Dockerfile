# syntax=docker/dockerfile:1

# ---- Build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore only what the API needs (shared build settings first)
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY versioning/versions.props versioning/
COPY HRManager.Domain/HRManager.Domain.csproj HRManager.Domain/
COPY HRManager.Application/HRManager.Application.csproj HRManager.Application/
COPY HRManager.Infrastructure/HRManager.Infrastructure.csproj HRManager.Infrastructure/
COPY HRManager.Infrastructure.Postgres/HRManager.Infrastructure.Postgres.csproj HRManager.Infrastructure.Postgres/
COPY HRManager.Infrastructure.SqlServer/HRManager.Infrastructure.SqlServer.csproj HRManager.Infrastructure.SqlServer/
COPY HRManager.API/HRManager.API.csproj HRManager.API/
RUN dotnet restore HRManager.API/HRManager.API.csproj

# Copy sources and publish
COPY HRManager.Domain/ HRManager.Domain/
COPY HRManager.Application/ HRManager.Application/
COPY HRManager.Infrastructure/ HRManager.Infrastructure/
COPY HRManager.Infrastructure.Postgres/ HRManager.Infrastructure.Postgres/
COPY HRManager.Infrastructure.SqlServer/ HRManager.Infrastructure.SqlServer/
COPY HRManager.API/ HRManager.API/
RUN dotnet publish HRManager.API/HRManager.API.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    -p:UseAppHost=false

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Npgsql optionally loads GSSAPI for Kerberos; the runtime image omits it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build --chown=$APP_UID /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "HRManager.API.dll"]
