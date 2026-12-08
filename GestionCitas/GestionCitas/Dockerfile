# Construir desde la carpeta de la solución:  docker build -f GestionCitas/Dockerfile -t gestioncitas .
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY GestionCitas/GestionCitas.csproj GestionCitas/
COPY GestionCitasData/GestionCitasData.csproj GestionCitasData/
RUN dotnet restore GestionCitas/GestionCitas.csproj
COPY . .
RUN dotnet publish GestionCitas/GestionCitas.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "GestionCitas.dll"]
