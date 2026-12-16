# Bouwt de Gameflow API als Docker-image
# Stap 1: publiceren met de .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Gameflow.Api/Gameflow.Api.csproj -c Release -o /out /p:UseAppHost=false

# Stap 2: alleen de runtime, zodat het image klein blijft (luistert op poort 8080)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENTRYPOINT ["dotnet", "Gameflow.Api.dll"]
