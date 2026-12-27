# Етап 7D — multi-stage збірка API (канон Stage-07, крок 7.4.1)
# Контекст збірки: ./backend/OperationMidnight.Api (див. docker-compose.yml)

# --- Stage 1: build ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OperationMidnight.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

# --- Stage 2: runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "OperationMidnight.Api.dll"]
