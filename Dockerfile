# ========================
# Build-Stage
# ========================
FROM mcr.microsoft.com/dotnet/sdk:8.0-bookworm-slim-arm64v8 AS build
WORKDIR /src

# Projektdateien kopieren
COPY . .

# Abhängigkeiten wiederherstellen
RUN dotnet restore

# Projekt bauen
RUN dotnet publish -c Release -o /app

# ========================
# Runtime-Stage
# ========================
FROM mcr.microsoft.com/dotnet/runtime:8.0-bookworm-slim-arm64v8 AS runtime
WORKDIR /app

# Publizierte Dateien aus der Build-Stage kopieren
COPY --from=build /app ./

# Container starten
ENTRYPOINT ["dotnet", "AirMetrics.dll"]
